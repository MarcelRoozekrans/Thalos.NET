using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using AwesomeAssertions.Execution;
using Microsoft.Extensions.Logging.Abstractions;
using Thalos.Mcp;

namespace Thalos.Tests.Mcp;

/// <summary><see cref="StdioServerProcess"/> driven directly: what a started server gets, and how its tree is ended.</summary>
public sealed class StdioServerProcessTests : IDisposable
{
    private static readonly TimeSpan HangGuard = TimeSpan.FromMinutes(2);

    private readonly string _root = Directory.CreateTempSubdirectory("thalos-process-").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // best effort
        }
    }

    /// <summary>
    /// The server starts with exactly the launch's environment: a name given a value has it, a name given
    /// <see langword="null"/> is unset, and a host variable the launch does not name is not inherited.
    /// Red, null: in the platform's start, write a null value as an empty one.
    /// Red, inherited: in UnixServerProcess.Start, drop <c>info.Environment.Clear()</c>.
    /// </summary>
    [Fact]
    public async Task A_server_starts_with_exactly_the_launchs_environment()
    {
        var hostOnly = $"THALOS_HOST_ONLY_{Guid.NewGuid():N}";
        System.Environment.SetEnvironmentVariable(hostOnly, "leaked");
        try
        {
            var dump = Path.Combine(_root, "env.txt");
            var environment = Environment();
            environment["THALOS_SET"] = "set";
            environment["THALOS_UNSET"] = null;
            using var process = StdioServerProcess.Start(Launch(["--dump-env", dump], environment));

            (await process.WaitForExitAsync(HangGuard)).Should().BeTrue("the server dumps its environment and exits");
            var lines = await File.ReadAllLinesAsync(dump);

            using var _scope = new AssertionScope();
            lines.Should().Contain("THALOS_SET=set");
            lines.Should().NotContain(l => l.StartsWith("THALOS_UNSET=", StringComparison.OrdinalIgnoreCase), "a null value leaves the name unset");
            lines.Should().NotContain(l => l.StartsWith(hostOnly + "=", StringComparison.OrdinalIgnoreCase), "nothing is inherited from the host");
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(hostOnly, null);
        }
    }

    /// <summary>
    /// The wait for the tree names the server while it still runs, and nothing once it was killed.
    /// Red, running: return an empty list from WaitForTreeExitAsync whatever the wait found.
    /// Red, killed: make Kill do nothing; the second wait then names the server too.
    /// </summary>
    [Fact]
    public async Task Waiting_for_the_tree_names_the_server_while_it_runs_and_nothing_once_it_was_killed()
    {
        using var process = StdioServerProcess.Start(Launch([], Environment()));

        var whileRunning = await process.WaitForTreeExitAsync(TimeSpan.Zero);
        process.Kill();
        var afterKill = await process.WaitForTreeExitAsync(HangGuard);

        using var _scope = new AssertionScope();
        whileRunning.Should().Contain(process.Id, "the server waits on its open standard input");
        afterKill.Should().BeEmpty("the kill ended the server and the wait saw it exit");
    }

    /// <summary>
    /// A file Windows cannot run fails the start with the system's error, after the job and pipes were created, and
    /// leaves nothing behind.
    /// Red: swallow the failure of CreateProcessW instead of throwing.
    /// </summary>
    [SkippableFact]
    public void A_file_Windows_cannot_run_fails_the_start_with_the_systems_error()
    {
        Skip.IfNot(OperatingSystem.IsWindows(), "Only Windows starts a server through CreateProcessW.");
        var bad = Path.Combine(_root, "not-a-program.exe");
        File.WriteAllText(bad, "this is text, not a program");

        var act = () => StdioServerProcess.Start(new StdioServerLaunch("bad", bad, [], Environment(), _root, TimeSpan.FromSeconds(1)));

        act.Should().Throw<Win32Exception>();
    }

    /// <summary>
    /// On Windows the stop ends every process in the server's job, however many there are: twenty children, more than
    /// the first listing of the job's processes holds, are all gone once the dispose returns.
    /// Red: in WindowsJobProcess.ListedProcessIds, return the first listing without growing it.
    /// </summary>
    [SkippableFact]
    public async Task Disposing_a_source_ends_every_process_in_its_servers_job()
    {
        Skip.IfNot(OperatingSystem.IsWindows(), "Only on Windows does a job object hold every process a server starts.");
        var pidFile = Path.Combine(_root, "children.pid");
        var definition = McpServerFixture.Definition("--spawn-child", pidFile, "--children", "20");
        var source = new McpToolSource("many", definition, NullLoggerFactory.Instance);
        var tools = await source.GetToolsAsync(default);
        tools.IsSuccess.Should().BeTrue(tools.IsFailure ? tools.Error.ToString() : "");
        var children = (await File.ReadAllLinesAsync(pidFile)).Where(l => l.Length > 0).Select(l => int.Parse(l, CultureInfo.InvariantCulture)).ToList();
        children.Should().HaveCount(20);

        await source.DisposeAsync().AsTask().WaitAsync(HangGuard);

        children.Where(IsRunning).Should().BeEmpty("every child is in the server's job, which the stop ended");
    }

    private StdioServerLaunch Launch(string[] arguments, IReadOnlyDictionary<string, string?> environment) =>
        new("process-test", "dotnet", [McpServerFixture.ServerDll, .. arguments], environment, _root, TimeSpan.FromSeconds(1));

    private static Dictionary<string, string?> Environment() =>
        StdioEnvironment.Build(new McpServerDefinition(), overrides: null, System.Environment.GetEnvironmentVariable);

    private static bool IsRunning(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false; // no process has that id any more
        }
    }
}
