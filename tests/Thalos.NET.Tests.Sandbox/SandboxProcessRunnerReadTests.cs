using Thalos.Sandbox;

namespace Thalos.Tests.Sandbox;

/// <summary>A process a sandbox runs can be silent for a long time, such as a build or a test run between two lines.</summary>
[Collection(CappedThreadPoolTests.Name)]
public sealed class SandboxProcessRunnerReadTests
{
    private static readonly TimeSpan HangGuard = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Waiting for the output of a silent process holds no thread-pool thread. Red: read the output with
    /// BeginOutputReadLine and BeginErrorReadLine in SandboxProcessRunner.Start; on Windows those reads block a worker
    /// thread each while the process is silent, and the queued work item never runs.
    /// </summary>
    [Fact]
    public async Task Waiting_for_silent_processes_holds_no_thread_pool_thread()
    {
        var runs = new List<Task<ProcessOutcome>>();
        using var stop = new CancellationTokenSource();
        var ran = await CappedThreadPool.QueuedWorkRunsAsync(
            count =>
            {
                for (var i = 0; i < count; i++)
                {
                    runs.Add(new SandboxProcessRunner().RunAsync(Silent(), stop.Token));
                }

                return stop;
            },
            static stop => stop.Cancel(),
            TimeSpan.FromSeconds(10));

        foreach (var run in runs)
        {
            try
            {
                await run.WaitAsync(HangGuard);
            }
            catch (OperationCanceledException)
            {
                // the run was stopped, which is how it ends here
            }
        }

        ran.Should().BeTrue("a run waiting for a silent process holds no worker thread while it waits");
    }

    private static ProcessSpec Silent() =>
        new("dotnet", [LoopbackSandbox.ServerDll, "--sleep-forever"], Path.GetTempPath(), TimeSpan.FromMinutes(10));
}
