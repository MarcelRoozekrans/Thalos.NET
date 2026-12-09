using System.Diagnostics;
using System.Globalization;
using AwesomeAssertions.Execution;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Thalos.Mcp;

namespace Thalos.Tests.Mcp;

/// <summary>
/// How Thalos starts and stops a stdio server: started without a shell, first asked to stop by the end of its standard
/// input, then killed.
/// </summary>
public sealed class StdioServerStopTests : IDisposable
{
    /// <summary>A bound that only a dispose waiting out a ten-minute shutdown timeout, or hanging, could reach.</summary>
    private static readonly TimeSpan HangGuard = TimeSpan.FromMinutes(2);

    private readonly string _root = Directory.CreateTempSubdirectory("thalos-stdio-").FullName;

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
    /// A server that exits once its standard input ends is stopped by that end, not by the kill after the shutdown
    /// timeout. The timeout is ten minutes, so a dispose that never closes the server's stdin, as ModelContextProtocol
    /// 2.2.0's does, cannot return within <see cref="HangGuard"/>.
    /// Red: in StdioServerTransport's stop, skip <c>CloseStandardInput</c>.
    /// </summary>
    [Fact]
    public async Task Disposing_a_source_closes_the_servers_stdin_so_a_willing_server_stops_without_the_shutdown_timeout()
    {
        var definition = McpServerFixture.Definition();
        definition.ShutdownTimeout = TimeSpan.FromMinutes(10);
        var source = new McpToolSource("stdin-close", definition, NullLoggerFactory.Instance);
        var tools = await source.GetToolsAsync(default);
        tools.IsSuccess.Should().BeTrue(tools.IsFailure ? tools.Error.ToString() : "");

        var dispose = Task.Run(async () => await source.DisposeAsync());
        var returned = await TaskTimeouts.WhenAnyOrDelayAsync(dispose, HangGuard) == dispose;

        returned.Should().BeTrue("the server exits when its standard input ends, long before the ten-minute shutdown timeout");
    }

    /// <summary>
    /// A server that stays alive after its input ends is killed once the shutdown timeout has passed, and the dispose
    /// returns only after it has exited.
    /// Red, killed: in StdioServerTransport's stop, skip <c>process.Kill()</c>; the server then outlives the dispose.
    /// </summary>
    [Fact]
    public async Task A_server_that_ignores_the_end_of_its_input_is_killed_after_the_shutdown_timeout()
    {
        var definition = McpServerFixture.Definition("--shutdown-delay-ms", "600000");
        definition.ShutdownTimeout = TimeSpan.FromSeconds(1);
        var source = new McpToolSource("stubborn", definition, NullLoggerFactory.Instance);
        var pid = await PidAsync(source);

        var dispose = Task.Run(async () => await source.DisposeAsync());
        var returned = await TaskTimeouts.WhenAnyOrDelayAsync(dispose, HangGuard) == dispose;
        var running = IsRunning(pid);

        using var _scope = new AssertionScope();
        returned.Should().BeTrue("the kill after the one-second shutdown timeout ends the server");
        running.Should().BeFalse("the dispose returns once the killed server has exited");
    }

    /// <summary>
    /// On Windows a batch file, such as the <c>npx.cmd</c> shim npm installs, is found through the server's own
    /// <c>PATH</c> and <c>PATHEXT</c> and run through <c>cmd.exe</c> inside the server's job: its arguments reach the
    /// program it starts, and the stop ends that program too.
    /// Red, found: resolve a bare name without <c>PATHEXT</c>, so <c>mcp-shim</c> is not found as <c>mcp-shim.cmd</c>.
    /// Red, arguments: drop the quoting in BatchCommandLine, so <c>x&amp;y</c> splits the command.
    /// Red, ended: start the batch file outside the job.
    /// </summary>
    [SkippableFact]
    public async Task A_batch_file_on_the_servers_PATH_starts_the_server_and_the_stop_ends_what_it_started()
    {
        Skip.IfNot(OperatingSystem.IsWindows(), "Batch files are a Windows command.");
        var shims = Directory.CreateDirectory(Path.Combine(_root, "shims")).FullName;
        await File.WriteAllTextAsync(Path.Combine(shims, "mcp-shim.cmd"), $"@dotnet \"{McpServerFixture.ServerDll}\" %*\r\n");
        var definition = McpServerFixture.Definition();
        definition.Command = "mcp-shim";
        definition.Args = ["a b", "x&y"];
        definition.Env = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["PATH"] = shims + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH"),
        };
        var source = new McpToolSource("shim", definition, NullLoggerFactory.Instance);
        var pid = await PidAsync(source);
        var args = await CallAsync(source, "args");

        await source.DisposeAsync().AsTask().WaitAsync(HangGuard);
        var running = IsRunning(pid);

        using var _scope = new AssertionScope();
        args.Should().Contain("a b").And.Contain("x&y", "each argument reaches the program the batch file starts unchanged");
        running.Should().BeFalse("the program the batch file started is in the server's job, which the stop ends");
    }

    /// <summary>
    /// <c>cmd.exe</c> would expand <c>%NAME%</c> in an argument for a batch file, so such an argument fails the start
    /// rather than reach the batch file changed.
    /// Red: drop the refusal of <c>%</c> in BatchCommandLine.
    /// </summary>
    [SkippableFact]
    public async Task A_percent_sign_in_an_argument_for_a_batch_file_fails_the_start()
    {
        Skip.IfNot(OperatingSystem.IsWindows(), "Batch files are a Windows command.");
        var shim = Path.Combine(_root, "mcp-shim.cmd");
        await File.WriteAllTextAsync(shim, $"@dotnet \"{McpServerFixture.ServerDll}\" %*\r\n");
        var definition = McpServerFixture.Definition();
        definition.Command = shim;
        definition.Args = ["%PATH%"];
        await using var source = new McpToolSource("shim", definition, NullLoggerFactory.Instance);

        var tools = await source.GetToolsAsync(default);

        tools.IsFailure.Should().BeTrue("cmd.exe would expand %PATH% before the batch file saw it");
    }

    private static async Task<int> PidAsync(McpToolSource source) =>
        int.Parse(await CallAsync(source, "pid"), CultureInfo.InvariantCulture);

    private static async Task<string> CallAsync(McpToolSource source, string tool)
    {
        var tools = await source.GetToolsAsync(default);
        tools.IsSuccess.Should().BeTrue(tools.IsFailure ? tools.Error.ToString() : "");
        var function = (AIFunction)tools.Value.Single(t => string.Equals(t.Name, tool, StringComparison.Ordinal));
        return ((TextContent)(await function.InvokeAsync(new AIFunctionArguments(StringComparer.Ordinal)))!).Text;
    }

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
