using System.Diagnostics;
using Thalos.Sandbox;

namespace Thalos.Tests.Sandbox;

public sealed class SandboxProcessRunnerTests
{
    /// <summary>
    /// The timeout runs on a fake clock, advanced only once the grandchild's pid file exists, so however slowly the
    /// child starts under load, the tree is complete when it times out. Red 1: in SandboxProcessRunner.Kill call
    /// process.Kill() without entireProcessTree, so the grandchild survives and the pid is still alive. Red 2: time the
    /// run with CancelAfter on the system clock again; the advance then times nothing out and the 30-second bound fails.
    /// </summary>
    [Fact]
    public async Task A_timed_out_process_tree_is_killed()
    {
        var dir = Directory.CreateTempSubdirectory("sandbox-runner").FullName;
        var pidFile = Path.Combine(dir, "grandchild.pid");
        TrackedProcess? grandchild = null;
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();
        // Far longer than any real wait here, so only the advance can time the run out.
        var spec = SpawnGrandchild(pidFile, dir) with { Timeout = TimeSpan.FromMinutes(10) };
        using var stop = new CancellationTokenSource();
        var run = new SandboxProcessRunner(clock).RunAsync(spec, stop.Token);
        try
        {
            grandchild = TrackedProcess.Of(await GrandchildPidAsync(pidFile, run, () => clock.Advance(spec.Timeout + TimeSpan.FromSeconds(1)), TimeSpan.FromMinutes(2)));
            run.IsCompleted.Should().BeFalse("nothing times out before the clock is advanced");

            clock.Advance(spec.Timeout + TimeSpan.FromSeconds(1));
            var finished = await TaskTimeouts.WhenAnyOrDelayAsync(run, TimeSpan.FromSeconds(30));
            finished.Should().BeSameAs(run, "the runner must return once the timeout passes");

            var outcome = await run;
            outcome.TimedOut.Should().BeTrue();
            outcome.ExitCode.Should().BeNull();
            (await IsGoneWithin(grandchild.Value, TimeSpan.FromSeconds(10))).Should().BeTrue("the grandchild must be killed with the tree");
        }
        finally
        {
            // A failure above can leave the tree running in dir; stop it first, or deleting dir fails and hides that failure.
            await StopAsync(stop, run);
            if (grandchild is { } started)
            {
                KillQuietly(started);
                await IsGoneWithin(started, TimeSpan.FromSeconds(10));
            }

            Directory.Delete(dir, recursive: true);
        }
    }

    /// <summary>Red: read only stdout, or only stderr, in SandboxProcessRunner.Start.</summary>
    [Fact]
    public async Task Output_from_both_streams_and_the_exit_code_are_captured()
    {
        var spec = OperatingSystem.IsWindows()
            ? new ProcessSpec("cmd", ["/c", "echo out& echo err 1>&2& exit 3"], Path.GetTempPath(), TimeSpan.FromSeconds(30))
            : new ProcessSpec("sh", ["-c", "echo out; echo err >&2; exit 3"], Path.GetTempPath(), TimeSpan.FromSeconds(30));

        var outcome = await new SandboxProcessRunner().RunAsync(spec, CancellationToken.None);

        outcome.TimedOut.Should().BeFalse();
        outcome.ExitCode.Should().Be(3);
        outcome.FullOutput.Should().Contain("out").And.Contain("err");
    }

    /// <summary>Red: in SandboxProcessRunner.RunAsync remove the catch around Start, so a missing executable throws.</summary>
    [Fact]
    public async Task An_executable_that_does_not_exist_is_reported_not_thrown()
    {
        var spec = new ProcessSpec("definitely-not-a-real-executable-xyz", [], Path.GetTempPath(), TimeSpan.FromSeconds(30));

        var outcome = await new SandboxProcessRunner().RunAsync(spec, CancellationToken.None);

        outcome.StartError.Should().NotBeNullOrEmpty();
        outcome.ExitCode.Should().BeNull();
        outcome.TimedOut.Should().BeFalse();
    }

    /// <summary>Red: in SandboxProcessRunner.RunAsync remove the catch around Start, so a missing working directory throws.</summary>
    [Fact]
    public async Task A_working_directory_that_does_not_exist_is_reported_not_thrown()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var spec = OperatingSystem.IsWindows()
            ? new ProcessSpec("cmd", ["/c", "echo hi"], missing, TimeSpan.FromSeconds(30))
            : new ProcessSpec("sh", ["-c", "echo hi"], missing, TimeSpan.FromSeconds(30));

        var outcome = await new SandboxProcessRunner().RunAsync(spec, CancellationToken.None);

        outcome.StartError.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// 2000 error lines then a summary line, with a 10000 character cap. Red: make OutputBuffer.ToString return the first
    /// max characters instead of the last, which turns the EndWith and newest-lines assertions red; count error lines from
    /// the retained text instead of as lines arrive, which turns the ErrorLineCount assertion red. The memory bound itself
    /// is asserted by <see cref="The_buffer_never_holds_more_than_twice_the_cap"/>, not here, because ToString trims on read.
    /// </summary>
    [Fact]
    public async Task Output_beyond_the_cap_is_bounded_keeps_the_end_and_still_counts_dropped_errors()
    {
        // About 40000 characters, four times the cap. The ten-minute limit is only a safety bound: the run takes seconds.
        const int lines = 2000;
        var spec = OperatingSystem.IsWindows()
            ? new ProcessSpec("cmd", ["/c", $"(for /L %i in (1,1,{lines}) do @echo f.cs: error E %i) & echo Passed!"], Path.GetTempPath(), TimeSpan.FromMinutes(10), MaxOutputChars: 10000)
            : new ProcessSpec("sh", ["-c", $"i=1; while [ $i -le {lines} ]; do echo \"f.cs: error E $i\"; i=$((i+1)); done; echo Passed!"], Path.GetTempPath(), TimeSpan.FromMinutes(10), MaxOutputChars: 10000);

        var outcome = await new SandboxProcessRunner().RunAsync(spec, CancellationToken.None);

        outcome.TimedOut.Should().BeFalse();
        outcome.FullOutput.Length.Should().BeLessThanOrEqualTo(10000);
        outcome.FullOutput.TrimEnd().Should().EndWith("Passed!");
        outcome.FullOutput.Should().Contain($"error E {lines}", "the newest lines survive, not the oldest");
        outcome.ErrorLineCount.Should().Be(lines);
    }

    /// <summary>
    /// Once each append returns, the buffer holds at most twice the cap, as RetainedLength documents. Red 1: remove the
    /// Remove call that trims in OutputBuffer.AppendLine, so the buffer grows without bound. Red 2: trim only past twice
    /// the cap plus 100, so an append can return holding more than twice the cap.
    /// </summary>
    [Fact]
    public void The_buffer_never_holds_more_than_twice_the_cap()
    {
        var buffer = new SandboxProcessRunner.OutputBuffer(1000);

        for (var i = 0; i < 5000; i++)
        {
            buffer.AppendLine(new string('x', 99));
            buffer.RetainedLength.Should().BeLessThanOrEqualTo(2 * 1000);
        }

        buffer.ToString().Length.Should().BeLessThanOrEqualTo(1000);
    }

    /// <summary>
    /// A child that starts a long-running grandchild and then writes its pid, through a temporary file and a rename so the
    /// test never reads a partly written pid. On Windows the script calls .NET directly: cmdlets such as Start-Process
    /// load their modules first, which on a busy machine has taken longer than the test's two-minute wait.
    /// </summary>
    private static ProcessSpec SpawnGrandchild(string pidFile, string dir) => OperatingSystem.IsWindows()
        ? new ProcessSpec(
            "powershell",
            [
                "-NoLogo", "-NoProfile", "-NonInteractive", "-Command",
                $"$i = [Diagnostics.ProcessStartInfo]::new('ping.exe', '-n 600 127.0.0.1'); $i.UseShellExecute = $false; $i.CreateNoWindow = $true; " +
                $"$p = [Diagnostics.Process]::Start($i); [IO.File]::WriteAllText('{pidFile}.tmp', [string]$p.Id); [IO.File]::Move('{pidFile}.tmp', '{pidFile}'); $p.WaitForExit()",
            ],
            dir,
            TimeSpan.FromSeconds(10))
        : new ProcessSpec("sh", ["-c", $"sleep 600 & echo $! > '{pidFile}.tmp' && mv '{pidFile}.tmp' '{pidFile}'; wait"], dir, TimeSpan.FromSeconds(3));

    /// <summary>
    /// Waits for the pid file the child writes once the grandchild runs, failing if the run ends first or the limit passes.
    /// A failure says how far the child got: whether the pid file or its temporary file exists, and what the child
    /// printed, which the run returns once <paramref name="timeOut"/> has moved its clock past its timeout.
    /// </summary>
    private static async Task<int> GrandchildPidAsync(string pidFile, Task<ProcessOutcome> run, Action timeOut, TimeSpan limit)
    {
        var waited = Stopwatch.StartNew();
        do
        {
            if (run.IsCompleted)
            {
                var ended = await run;
                throw new InvalidOperationException($"the run ended before its child started the grandchild: {Describe(pidFile, ended)}");
            }

            if (await ReadPidAsync(pidFile) is { } pid)
            {
                return pid;
            }

            await Task.Delay(100);
        }
        while (waited.Elapsed < limit);

        if (await ReadPidAsync(pidFile) is { } last)
        {
            return last; // written while this poll waited for its turn
        }

        timeOut();
        var outcome = await TaskTimeouts.WhenAnyOrDelayAsync(run, TimeSpan.FromSeconds(30)) == run ? await run : null;
        throw new TimeoutException($"the child did not start its grandchild within {limit}: {Describe(pidFile, outcome)}");
    }

    private static async Task<int?> ReadPidAsync(string pidFile)
    {
        try
        {
            return File.Exists(pidFile)
                && int.TryParse((await File.ReadAllTextAsync(pidFile)).Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var pid)
                && pid > 0
                ? pid
                : null;
        }
        catch (IOException)
        {
            return null; // still being written
        }
    }

    private static string Describe(string pidFile, ProcessOutcome? outcome) =>
        $"pid file {(File.Exists(pidFile) ? "exists" : "missing")}, temporary file {(File.Exists(pidFile + ".tmp") ? "exists" : "missing")}, "
        + (outcome is null ? "the run did not end once timed out" : $"exit code {outcome.ExitCode?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none"}, start error '{outcome.StartError}', output '{outcome.FullOutput}'");

    /// <summary>Cancels <paramref name="run"/>, which kills its tree, and waits for it to return.</summary>
    private static async Task StopAsync(CancellationTokenSource stop, Task<ProcessOutcome> run)
    {
        await stop.CancelAsync();
        try
        {
            await run;
        }
        catch (OperationCanceledException)
        {
            // The expected end of a run cancelled before it finished.
        }
    }

    private static async Task<bool> IsGoneWithin(TrackedProcess process, TimeSpan limit)
    {
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < limit)
        {
            if (!process.IsRunning)
            {
                return true;
            }

            await Task.Delay(100);
        }

        return !process.IsRunning;
    }

    /// <summary>Kills the tracked process's tree, unless its id now belongs to another process.</summary>
    private static void KillQuietly(TrackedProcess tracked)
    {
        try
        {
            using var process = Process.GetProcessById(tracked.Id);
            if (process.StartTime == tracked.StartTime)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Already gone.
        }
    }
}
