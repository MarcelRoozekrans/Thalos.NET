using System.Diagnostics;

namespace Thalos.Tests.Mcp;

/// <summary>
/// A test that checks a process ended must check that process, not whichever process holds its id now: Windows hands a
/// freed id to the next process within milliseconds, and the test run starts processes in parallel.
/// </summary>
public sealed class TrackedProcessTests
{
    [Fact]
    public async Task A_tracked_process_reads_running_until_it_exits()
    {
        using var process = Sleeper();
        var tracked = TrackedProcess.Of(process.Id);

        var runningBefore = tracked.IsRunning;
        process.Kill();
        await process.WaitForExitAsync();

        runningBefore.Should().BeTrue();
        tracked.IsRunning.Should().BeFalse();
    }

    /// <summary>
    /// The reuse case, made with this test process standing in for the process that was given the id. Red: compare only
    /// the id in IsRunning; the process then reads as running.
    /// </summary>
    [Fact]
    public void A_process_that_was_given_the_id_later_is_not_the_tracked_one()
    {
        using var current = Process.GetCurrentProcess();
        var earlier = new TrackedProcess(current.Id, current.StartTime - TimeSpan.FromSeconds(1));

        earlier.IsRunning.Should().BeFalse("the process holding the id started after the tracked one");
    }

    private static Process Sleeper() => Process.Start(OperatingSystem.IsWindows()
        ? new ProcessStartInfo("ping", ["-n", "600", "127.0.0.1"]) { UseShellExecute = false, CreateNoWindow = true }
        : new ProcessStartInfo("sleep", ["600"]) { UseShellExecute = false })!;
}
