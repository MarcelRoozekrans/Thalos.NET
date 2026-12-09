using System.Diagnostics;
using System.Text;

namespace Thalos.Mcp;

/// <summary>What starts a stdio MCP server: the definition's command, already substituted for a run-scoped server.</summary>
/// <param name="Name">The server's name, for logs and the MCP client's endpoint name.</param>
/// <param name="Command">The executable or batch file to start; see <see cref="WindowsCommandLine"/> for how Windows finds it.</param>
/// <param name="Arguments">The arguments, passed unchanged: no shell expands or splits them.</param>
/// <param name="Environment">
/// The whole environment the server starts with, from <see cref="StdioEnvironment.Build"/>; nothing is inherited from the
/// host. A <see langword="null"/> value leaves the name unset.
/// </param>
/// <param name="WorkingDirectory">The server's working directory, or <see langword="null"/> for the host's current directory.</param>
/// <param name="ShutdownTimeout">How long a stop waits, after closing the server's standard input, before it kills the server.</param>
internal sealed record StdioServerLaunch(
    string Name, string Command, IReadOnlyList<string> Arguments, IReadOnlyDictionary<string, string?> Environment,
    string? WorkingDirectory, TimeSpan ShutdownTimeout);

/// <summary>
/// A started stdio MCP server and every process it starts. On Windows the server runs inside a job object
/// (<see cref="WindowsJobProcess"/>), so the whole tree is known and ended without a process listing; elsewhere it is a
/// plain <see cref="Process"/> (<see cref="UnixServerProcess"/>).
/// </summary>
internal abstract class StdioServerProcess : IDisposable
{
    /// <summary>The UTF-8 encoding without a byte-order mark, which the MCP stdio transport speaks.</summary>
    protected static readonly UTF8Encoding NoBomUtf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>The server process's id.</summary>
    public abstract int Id { get; }

    /// <summary>The server's standard input, written by the client.</summary>
    public abstract Stream StandardInput { get; }

    /// <summary>The server's standard output, read by the client.</summary>
    public abstract Stream StandardOutput { get; }

    /// <summary>The server's standard error.</summary>
    public abstract Stream StandardError { get; }

    /// <summary>Starts <paramref name="launch"/>.</summary>
    /// <exception cref="FileNotFoundException">The command was not found.</exception>
    /// <exception cref="ArgumentException">The command cannot be started with these arguments.</exception>
    /// <exception cref="System.ComponentModel.Win32Exception">The operating system refused to start it.</exception>
    public static StdioServerProcess Start(StdioServerLaunch launch) =>
        OperatingSystem.IsWindows() ? WindowsJobProcess.Start(launch) : UnixServerProcess.Start(launch);

    /// <summary>Ends the server's standard input, which asks a stdio server to exit.</summary>
    public abstract void CloseStandardInput();

    /// <summary>Whether the server, and on Windows every process it started, exited on its own within <paramref name="timeout"/>.</summary>
    public abstract Task<bool> WaitForExitAsync(TimeSpan timeout);

    /// <summary>Kills the server and every process of its tree that can be found.</summary>
    public abstract void Kill();

    /// <summary>
    /// Waits, for at most <paramref name="timeout"/>, until every process of the tree has exited and closed its handles.
    /// The ids of the processes still running when the wait ended; empty when none is.
    /// </summary>
    public abstract Task<IReadOnlyList<int>> WaitForTreeExitAsync(TimeSpan timeout);

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the process's handles; on Windows closing the job also kills anything still in it.</summary>
    protected abstract void Dispose(bool disposing);
}

/// <summary>
/// A stdio server off Windows: a <see cref="Process"/> started without a shell, with exactly the launch's environment.
/// Its kill ends the process tree .NET can find from the server; a process the server left running after it exited on
/// its own is no longer in that tree and is not ended.
/// </summary>
internal sealed class UnixServerProcess : StdioServerProcess
{
    private readonly Process _process;

    private UnixServerProcess(Process process) => _process = process;

    /// <inheritdoc />
    public override int Id => _process.Id;

    /// <inheritdoc />
    public override Stream StandardInput => _process.StandardInput.BaseStream;

    /// <inheritdoc />
    public override Stream StandardOutput => _process.StandardOutput.BaseStream;

    /// <inheritdoc />
    public override Stream StandardError => _process.StandardError.BaseStream;

    /// <summary>Starts <paramref name="launch"/> as a <see cref="Process"/>.</summary>
    public static new UnixServerProcess Start(StdioServerLaunch launch)
    {
        var info = new ProcessStartInfo
        {
            FileName = launch.Command,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = launch.WorkingDirectory ?? System.Environment.CurrentDirectory,
            StandardInputEncoding = NoBomUtf8,
            StandardOutputEncoding = NoBomUtf8,
            StandardErrorEncoding = NoBomUtf8,
        };
        foreach (var argument in launch.Arguments)
        {
            info.ArgumentList.Add(argument);
        }

        info.Environment.Clear();
        foreach (var (name, value) in launch.Environment)
        {
            if (value is null)
            {
                info.Environment.Remove(name);
            }
            else
            {
                info.Environment[name] = value;
            }
        }

        var process = new Process { StartInfo = info };
        try
        {
            process.Start();
            return new UnixServerProcess(process);
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public override void CloseStandardInput() => _process.StandardInput.Close();

    /// <inheritdoc />
    public override async Task<bool> WaitForExitAsync(TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await _process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public override void Kill()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // it exited in the meantime
        }
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<int>> WaitForTreeExitAsync(TimeSpan timeout) =>
        await WaitForExitAsync(timeout).ConfigureAwait(false) ? [] : [_process.Id];

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _process.Dispose();
        }
    }
}
