using Thalos.Git.Workspaces;

namespace Thalos.Tests.Git.Workspaces;

/// <summary>A git command that outlives <see cref="GitWorkspaceOptions.CommandTimeout"/> is killed, with every process it started.</summary>
public sealed class GitCliTimeoutTests : IDisposable
{
    private const string HangingCommand = "thalos-hang";

    /// <summary>
    /// Long enough that the fake git, started through a shell on a busy CI runner, answers its version check and starts
    /// its helper well before the command under test is killed.
    /// </summary>
    private static readonly TimeSpan TimeoutUnderTest = TimeSpan.FromSeconds(5);

    /// <summary>A helper lifetime that ends about three seconds after the kill.</summary>
    private const int HelperOutlivesTheKill = 8;
    private readonly string _temp = Directory.CreateTempSubdirectory("thalos-gitcli-timeout-").FullName;

    /// <summary>
    /// A timed-out command returns only once the processes holding git's output have exited, not as soon as the kill is
    /// sent. Killing a process is asynchronous, so a caller that cleans up after the timeout, such as the clone removing
    /// its temporary directory, would otherwise race processes that are still running in it. The helper here leaves
    /// git's process tree before the kill, so it outlives the kill by a few seconds, the way a killed process on
    /// Windows can still be exiting when the kill returns. Red: return right after the kill in GitCli.WaitForExitAsync.
    /// </summary>
    [Fact]
    public async Task A_timed_out_command_returns_once_the_processes_holding_its_output_have_exited()
    {
        var exited = Path.Combine(_temp, "helper-exited");
        var cli = new GitCli(new GitWorkspaceOptions
        {
            DataRoot = Path.Combine(_temp, "data"),
            GitExecutable = WriteGit(exited, HelperOutlivesTheKill),
            CommandTimeout = TimeoutUnderTest,
        });
        var version = await cli.RunAsync(_temp, ["--version"], null, null, CancellationToken.None);
        version.Succeeded.Should().BeTrue(version.StdErr);

        var result = await cli.RunAsync(_temp, [HangingCommand], null, null, CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));

        result.TimedOut.Should().BeTrue();
        File.Exists(exited).Should().BeTrue("the call must wait until the helper that still held git's output has exited");
    }

    /// <summary>
    /// A cancelled command also returns only once the processes holding git's output have exited, before the
    /// <see cref="OperationCanceledException"/> reaches the caller. Red: rethrow right after the kill in
    /// GitCli.WaitForExitAsync.
    /// </summary>
    [Fact]
    public async Task A_cancelled_command_throws_once_the_processes_holding_its_output_have_exited()
    {
        var exited = Path.Combine(_temp, "helper-exited");
        var cli = new GitCli(new GitWorkspaceOptions
        {
            DataRoot = Path.Combine(_temp, "data"),
            GitExecutable = WriteGit(exited, HelperOutlivesTheKill),
            CommandTimeout = TimeSpan.FromMinutes(10),
        });
        var version = await cli.RunAsync(_temp, ["--version"], null, null, CancellationToken.None);
        version.Succeeded.Should().BeTrue(version.StdErr);

        using var cancel = new CancellationTokenSource(TimeoutUnderTest);
        var call = () => cli.RunAsync(_temp, [HangingCommand], null, null, cancel.Token).WaitAsync(TimeSpan.FromMinutes(2));

        await call.Should().ThrowAsync<OperationCanceledException>();
        File.Exists(exited).Should().BeTrue("the call must wait until the helper that still held git's output has exited");
    }

    /// <summary>
    /// The wait after the kill is bounded: a process that left git's tree and keeps its output open far longer, see
    /// issue #643, does not hold the call. Red: wait for the streams without a bound in GitCli.DrainAsync.
    /// </summary>
    [Fact]
    public async Task A_timed_out_command_stops_waiting_for_a_process_that_keeps_its_output_open()
    {
        var exited = Path.Combine(_temp, "helper-exited");
        var cli = new GitCli(new GitWorkspaceOptions
        {
            DataRoot = Path.Combine(_temp, "data"),
            GitExecutable = WriteGit(exited, helperSeconds: 60),
            CommandTimeout = TimeoutUnderTest,
        });
        var version = await cli.RunAsync(_temp, ["--version"], null, null, CancellationToken.None);
        version.Succeeded.Should().BeTrue(version.StdErr);

        var result = await cli.RunAsync(_temp, [HangingCommand], null, null, CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(2));

        result.TimedOut.Should().BeTrue();
        File.Exists(exited).Should().BeFalse("the call stops waiting long before the helper exits");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_temp, recursive: true);
        }
        catch (IOException)
        {
            // best effort
        }
    }

    /// <summary>
    /// A git that, called with <see cref="HangingCommand"/>, starts a helper outside its own process tree that keeps
    /// git's standard error open for <paramref name="helperSeconds"/> seconds and then creates <paramref name="exited"/>,
    /// and then hangs. It answers <c>--version</c> itself, so the version check costs no real git, and it is the real git
    /// otherwise. The helper is started by a shell that exits at once, so it has no
    /// living parent in the tree that the kill walks.
    /// </summary>
    private string WriteGit(string exited, int helperSeconds)
    {
        if (OperatingSystem.IsWindows())
        {
            var path = Path.Combine(_temp, "hanging-git.cmd");
            ExecutableScript.Write(path,
                "@echo off\r\n" +
                "echo %*| findstr /c:\"--version\" >nul\r\n" +
                "if not errorlevel 1 (echo git version 2.43.0& exit /b 0)\r\n" +
                $"echo %*| findstr /c:\"{HangingCommand}\" >nul\r\n" +
                "if errorlevel 1 (git %* & exit /b)\r\n" +
                $"cmd /c start \"\" /b cmd /c \"ping -n {helperSeconds + 1} 127.0.0.1 >nul & type nul > \"{exited}\"\"\r\n" +
                "ping -n 600 127.0.0.1 >nul\r\n");
            return path;
        }

        var script = Path.Combine(_temp, "hanging-git");
        ExecutableScript.Write(script,
            "#!/bin/sh\n" +
            "case \" $* \" in *\" --version \"*) echo 'git version 2.43.0'; exit 0 ;; esac\n" +
            $"case \" $* \" in *\" {HangingCommand} \"*) ;; *) exec git \"$@\" ;; esac\n" +
            $"( ( sleep {helperSeconds}; : > '{exited}' ) & )\n" +
            "exec sleep 600\n");
        return script;
    }
}
