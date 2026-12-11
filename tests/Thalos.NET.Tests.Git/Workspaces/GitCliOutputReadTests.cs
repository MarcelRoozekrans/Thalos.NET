using AwesomeAssertions.Execution;
using Thalos.Git.Workspaces;

namespace Thalos.Tests.Git.Workspaces;

/// <summary>A git command can be silent for a long time, such as a fetch from a slow remote.</summary>
[Collection(CappedThreadPoolTests.Name)]
public sealed class GitCliOutputReadTests : IDisposable
{
    private const string SilentCommand = "thalos-silent";
    private static readonly TimeSpan HangGuard = TimeSpan.FromMinutes(2);
    private readonly string _temp = Directory.CreateTempSubdirectory("thalos-gitcli-read-").FullName;
    private readonly string _markers;

    public GitCliOutputReadTests() => _markers = Directory.CreateDirectory(Path.Combine(_temp, "markers")).FullName;

    /// <summary>
    /// Waiting for the output of a silent git holds no thread-pool thread. Red: read the output with BeginOutputReadLine
    /// and BeginErrorReadLine in GitCli.ExecuteAsync; on Windows those reads block a worker thread each while git is
    /// silent, and the queued work item never runs.
    /// </summary>
    [Fact]
    public async Task Waiting_for_silent_git_commands_holds_no_thread_pool_thread()
    {
        var cli = new GitCli(new GitWorkspaceOptions { DataRoot = Path.Combine(_temp, "data"), GitExecutable = WriteGit(), CommandTimeout = TimeSpan.FromMinutes(10) });
        var version = await cli.RunAsync(_temp, ["--version"], null, null, CancellationToken.None); // checks the version once, before the cap
        version.Succeeded.Should().BeTrue(version.StdErr);

        var calls = new List<Task<GitCliResult>>();
        using var stop = new CancellationTokenSource();
        var endedBeforeTheStop = -1;
        var ran = await CappedThreadPool.QueuedWorkRunsAsync(
            count =>
            {
                for (var i = 0; i < count; i++)
                {
                    calls.Add(cli.RunAsync(_temp, [SilentCommand], null, null, stop.Token));
                }

                CappedThreadPool.UntilMarked(_markers, count, HangGuard);
            },
            () =>
            {
                endedBeforeTheStop = calls.Count(call => call.IsCompleted);
                stop.Cancel();
            },
            TimeSpan.FromSeconds(10));

        var endings = new List<string>();
        foreach (var call in calls)
        {
            try
            {
                var result = await call.WaitAsync(HangGuard);
                endings.Add($"ended on its own: exit code {result.ExitCode}, stderr '{result.StdErr}'");
            }
            catch (OperationCanceledException)
            {
                // the call was stopped, which is how it ends here
            }
        }

        using var _ = new AssertionScope();
        endings.Should().BeEmpty("every git stays silent and running until the call is stopped");
        endedBeforeTheStop.Should().Be(0, "every call was still waiting when the work item was queued");
        ran.Should().BeTrue("a call waiting for a silent git holds no worker thread while it waits");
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
    /// A git that, when its last argument is <see cref="SilentCommand"/>, creates a marker file of its own and then waits
    /// silently for ten minutes, and that is the real git otherwise.
    /// </summary>
    private string WriteGit()
    {
        if (OperatingSystem.IsWindows())
        {
            var path = Path.Combine(_temp, "silent-git.cmd");
            ExecutableScript.Write(path,
                "@echo off\r\n" +
                $"echo %*| findstr /r /c:\" {SilentCommand}$\" >nul\r\n" +
                "if errorlevel 1 (git %* & exit /b)\r\n" +
                $"type nul > \"{_markers}\\%RANDOM%%RANDOM%%RANDOM%\"\r\n" +
                "ping -n 600 127.0.0.1 >nul\r\n");
            return path;
        }

        var script = Path.Combine(_temp, "silent-git");
        ExecutableScript.Write(script,
            "#!/bin/sh\n" +
            "for last; do :; done\n" +
            $"[ \"$last\" = {SilentCommand} ] || exec git \"$@\"\n" +
            $": > '{_markers}/'$$\n" +
            "exec sleep 600\n");
        return script;
    }
}
