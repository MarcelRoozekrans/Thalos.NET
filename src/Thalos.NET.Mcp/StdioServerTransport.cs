using System.Globalization;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Thalos.Mcp;

/// <summary>
/// The stdio transport Thalos uses for every stdio MCP server, host-wide and run-scoped, in place of the SDK's
/// <see cref="StdioClientTransport"/>. It starts the server itself (<see cref="StdioServerProcess"/>) and speaks MCP
/// over the process's pipes through the SDK's <see cref="StreamClientTransport"/>.
/// </summary>
/// <remarks>
/// <para>
/// Why not the SDK's: on Windows it starts every server as <c>cmd.exe /c</c>, which expands <c>%NAME%</c> in arguments,
/// and its stop waits for that wrapper alone, so the server could outlive the stop and hold its working directory
/// (Thalos.NET issue 192, modelcontextprotocol/csharp-sdk 1751 and 1894). ModelContextProtocol 2.2.0 also never closes
/// the server's standard input, so every stop waits the full shutdown timeout (csharp-sdk 1836).
/// </para>
/// <para>
/// A session's stop, its dispose, runs once: it closes the server's standard input, waits up to
/// <see cref="StdioServerLaunch.ShutdownTimeout"/> for the server (on Windows the whole job) to exit, kills what is left,
/// then waits up to <see cref="TerminationWait"/> until every process has exited and closed its handles. Only then does
/// the dispose return, so the server's working directory is free.
/// </para>
/// </remarks>
/// <param name="launch">What to start.</param>
/// <param name="loggerFactory">Creates the transport's logger and is passed to the SDK's stream transport.</param>
/// <param name="waitForTreeExit">
/// A test seam for the wait after the kill: given the process and the wait left, the ids still running.
/// <see langword="null"/>, the default, is <see cref="StdioServerProcess.WaitForTreeExitAsync"/>.
/// </param>
internal sealed partial class StdioServerTransport(
    StdioServerLaunch launch, ILoggerFactory loggerFactory, Func<StdioServerProcess, TimeSpan, Task<IReadOnlyList<int>>>? waitForTreeExit = null)
    : IClientTransport
{
    /// <summary>
    /// How long a stop waits, after the kill, for the server's processes to finish exiting and close their handles.
    /// Termination is asynchronous and can lag by seconds under load; this only keeps a process that never finishes
    /// exiting from holding a stop forever. It is not <see cref="StdioServerLaunch.ShutdownTimeout"/>, the grace period a
    /// server gets to exit on its own before the kill.
    /// </summary>
    public static readonly TimeSpan TerminationWait = TimeSpan.FromSeconds(30);

    private readonly ILogger _logger = loggerFactory.CreateLogger<StdioServerTransport>();
    private Session? _session;

    /// <inheritdoc />
    public string Name => launch.Name;

    /// <inheritdoc />
    public async Task<ITransport> ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        StdioServerProcess process;
        try
        {
            process = StdioServerProcess.Start(launch);
        }
        catch (Exception ex)
        {
            LogStartFailed(_logger, ex, launch.Name, ex.Message);
            throw new IOException($"Failed to start MCP server '{launch.Name}': {ex.Message}", ex);
        }

        LogStarted(_logger, launch.Name, process.Id);
        var inner = await new StreamClientTransport(process.StandardInput, process.StandardOutput, loggerFactory)
            .ConnectAsync(CancellationToken.None).ConfigureAwait(false);
        var session = new Session(this, process, inner);
        Volatile.Write(ref _session, session);
        return session;
    }

    /// <summary>
    /// Stops the last connected session, if any, and waits until its stop has finished; a session already stopped, or
    /// stopping, is waited for, not stopped again. For a caller whose connect failed before a client took the session.
    /// </summary>
    public ValueTask StopAsync() => Volatile.Read(ref _session) is { } session ? session.DisposeAsync() : ValueTask.CompletedTask;

    /// <summary>The stop sequence; see the class remarks.</summary>
    private async Task StopAsync(StdioServerProcess process, ITransport inner)
    {
        try
        {
            try
            {
                process.CloseStandardInput();
            }
            catch (IOException)
            {
                // the server already closed its end
            }

            if (!await process.WaitForExitAsync(launch.ShutdownTimeout).ConfigureAwait(false))
            {
                LogKilling(_logger, launch.Name, process.Id, launch.ShutdownTimeout);
                process.Kill();
            }

            var stillRunning = waitForTreeExit is { } wait
                ? await wait(process, TerminationWait).ConfigureAwait(false)
                : await process.WaitForTreeExitAsync(TerminationWait).ConfigureAwait(false);
            if (stillRunning.Count > 0)
            {
                LogNotEnded(_logger, launch.Name, string.Join(", ", stillRunning.Select(pid => pid.ToString(CultureInfo.InvariantCulture))), TerminationWait);
            }
        }
        catch (Exception ex)
        {
            LogStopFailed(_logger, ex, launch.Name);
        }
        finally
        {
            await inner.DisposeAsync().ConfigureAwait(false); // the pipes are closed by now, so its reader ends at once
            process.Dispose(); // on Windows closing the job kills anything a failed stop left in it
        }
    }

    /// <summary>Copies the server's standard error to the log, line by line, until the server closes it.</summary>
    private void LogStandardError(StdioServerProcess process)
    {
        var thread = new Thread(() =>
        {
            try
            {
                using var reader = new StreamReader(process.StandardError, StdioEncoding);
                while (reader.ReadLine() is { } line)
                {
                    LogStandardErrorLine(_logger, launch.Name, line);
                }
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                // the session was stopped
            }
        })
        {
            IsBackground = true, // a blocking pipe read on its own thread, not a thread-pool thread
            Name = "Thalos MCP stderr",
        };
        thread.Start();
    }

    private static readonly System.Text.UTF8Encoding StdioEncoding = new(encoderShouldEmitUTF8Identifier: false);

    [LoggerMessage(EventId = 330, Level = LogLevel.Information, Message = "MCP server '{Server}' started as process {Pid}")]
    private static partial void LogStarted(ILogger logger, string server, int pid);

    [LoggerMessage(EventId = 331, Level = LogLevel.Warning, Message = "MCP server '{Server}' could not be started: {Error}")]
    private static partial void LogStartFailed(ILogger logger, Exception exception, string server, string error);

    [LoggerMessage(EventId = 332, Level = LogLevel.Information, Message = "MCP server '{Server}' stderr: {Line}")]
    private static partial void LogStandardErrorLine(ILogger logger, string server, string line);

    [LoggerMessage(EventId = 333, Level = LogLevel.Debug, Message = "MCP server '{Server}' (process {Pid}) did not exit within {Timeout} of its input closing; killing it")]
    private static partial void LogKilling(ILogger logger, string server, int pid, TimeSpan timeout);

    [LoggerMessage(EventId = 334, Level = LogLevel.Warning, Message = "MCP server '{Server}' left processes {Pids} not exited {Timeout} after they were killed; its working directory may still be in use")]
    private static partial void LogNotEnded(ILogger logger, string server, string pids, TimeSpan timeout);

    [LoggerMessage(EventId = 335, Level = LogLevel.Warning, Message = "Stopping MCP server '{Server}' failed")]
    private static partial void LogStopFailed(ILogger logger, Exception exception, string server);

    /// <summary>
    /// One connected server: the SDK's stream session over its pipes, and the process. Messages go through the stream
    /// session; the dispose runs the transport's stop sequence once, and every caller waits for that one stop.
    /// </summary>
    private sealed class Session : ITransport
    {
        private readonly StdioServerTransport _owner;
        private readonly StdioServerProcess _process;
        private readonly ITransport _inner;
        private readonly Lazy<Task> _stop;

        public Session(StdioServerTransport owner, StdioServerProcess process, ITransport inner)
        {
            _owner = owner;
            _process = process;
            _inner = inner;
            _stop = new(() => _owner.StopAsync(_process, _inner), LazyThreadSafetyMode.ExecutionAndPublication);
            owner.LogStandardError(process);
        }

        public string? SessionId => _inner.SessionId;

        public ChannelReader<JsonRpcMessage> MessageReader => _inner.MessageReader;

        public Task SendMessageAsync(JsonRpcMessage message, CancellationToken cancellationToken = default) =>
            _inner.SendMessageAsync(message, cancellationToken);

        public ValueTask DisposeAsync() => new(_stop.Value);
    }
}
