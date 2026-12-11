using AwesomeAssertions.Execution;
using Thalos.Sandbox;

namespace Thalos.Tests.Sandbox;

/// <summary>A process a sandbox runs can be silent for a long time, such as a build or a test run between two lines.</summary>
[Collection(CappedThreadPoolTests.Name)]
public sealed class SandboxProcessRunnerReadTests : IDisposable
{
    private static readonly TimeSpan HangGuard = TimeSpan.FromMinutes(2);
    private readonly string _markers = Directory.CreateTempSubdirectory("thalos-runner-read-").FullName;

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
        var endedBeforeTheStop = -1;
        var ran = await CappedThreadPool.QueuedWorkRunsAsync(
            count =>
            {
                for (var i = 0; i < count; i++)
                {
                    runs.Add(new SandboxProcessRunner().RunAsync(Silent(Path.Combine(_markers, $"{i}.started")), stop.Token));
                }

                CappedThreadPool.UntilMarked(_markers, count, HangGuard);
            },
            () =>
            {
                endedBeforeTheStop = runs.Count(run => run.IsCompleted);
                stop.Cancel();
            },
            TimeSpan.FromSeconds(10));

        var endings = new List<string>();
        foreach (var run in runs)
        {
            try
            {
                var outcome = await run.WaitAsync(HangGuard);
                endings.Add($"ended on its own: exit code {outcome.ExitCode}, start error '{outcome.StartError}', output '{outcome.FullOutput}'");
            }
            catch (OperationCanceledException)
            {
                // the run was stopped, which is how it ends here
            }
        }

        using var _ = new AssertionScope();
        endings.Should().BeEmpty("every process stays silent and running until the run is stopped");
        endedBeforeTheStop.Should().Be(0, "every run was still waiting when the work item was queued");
        ran.Should().BeTrue("a run waiting for a silent process holds no worker thread while it waits");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_markers, recursive: true);
        }
        catch (IOException)
        {
            // best effort
        }
    }

    /// <summary>The test server, which creates <paramref name="marker"/> and then does nothing, silently, until killed.</summary>
    private static ProcessSpec Silent(string marker) =>
        new("dotnet", [LoopbackSandbox.ServerDll, "--started-file", marker, "--sleep-forever"], Path.GetTempPath(), TimeSpan.FromMinutes(10));
}
