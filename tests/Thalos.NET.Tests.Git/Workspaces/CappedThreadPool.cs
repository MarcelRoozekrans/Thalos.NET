namespace Thalos.Tests;

/// <summary>
/// The tests that cap the thread pool. The cap is process-wide, so they run alone, after the tests that run in parallel.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class CappedThreadPoolTests
{
    public const string Name = "Capped thread pool";
}

/// <summary>
/// Shows whether waiting readers of child processes hold thread-pool threads. A reader that blocks a worker thread while
/// it waits for output takes that thread from everything else in the process. On a machine whose CPU is saturated, such
/// as a CI runner running test assemblies side by side, the pool adds no threads, so once the blocked readers hold the
/// minimum number of workers, no queued work runs: timers, continuations and test bodies stall until some reader reads.
/// Capping the pool's workers at that minimum makes the same condition deterministic.
/// </summary>
internal static class CappedThreadPool
{
    /// <summary>
    /// Caps the pool's worker threads at their minimum, starts readers with <paramref name="start"/>, given that minimum,
    /// queues one work item and reports whether it ran within <paramref name="wait"/>. Runs on a thread of its own, so the
    /// check needs no pool thread. The cap is lifted before <paramref name="stop"/> ends the readers; it is called even
    /// when <paramref name="start"/> threw, so it ends whatever was started, which the caller keeps track of.
    /// </summary>
    /// <exception cref="InvalidOperationException">The pool refused the cap.</exception>
    public static Task<bool> QueuedWorkRunsAsync(Action<int> start, Action stop, TimeSpan wait)
    {
        var outcome = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                outcome.TrySetResult(Check(start, stop, wait));
            }
            catch (Exception ex)
            {
                outcome.TrySetException(ex);
            }
        })
        {
            IsBackground = true,
            Name = "Capped thread pool check",
        };
        thread.Start();
        return outcome.Task;
    }

    /// <summary>
    /// Waits, on the calling thread and without the pool, until <paramref name="directory"/> holds
    /// <paramref name="count"/> files: the markers that silent children write once they run. For a start callback, so
    /// the work item is queued only once every reader waits on a child that runs and is silent.
    /// </summary>
    /// <exception cref="TimeoutException">Fewer markers appeared within <paramref name="limit"/>.</exception>
    public static void UntilMarked(string directory, int count, TimeSpan limit)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (Directory.GetFiles(directory).Length < count)
        {
            if (waited.Elapsed > limit)
            {
                throw new TimeoutException($"{Directory.GetFiles(directory).Length} of {count} children marked that they run within {limit}");
            }

            Thread.Sleep(20);
        }
    }

    private static bool Check(Action<int> start, Action stop, TimeSpan wait)
    {
        ThreadPool.GetMinThreads(out var minWorkers, out _);
        ThreadPool.GetMaxThreads(out var maxWorkers, out var maxIo);
        if (!ThreadPool.SetMaxThreads(minWorkers, maxIo))
        {
            throw new InvalidOperationException($"The thread pool refused a cap of {minWorkers} worker threads.");
        }

        var capped = true;
        try
        {
            start(minWorkers);
            using var ran = new ManualResetEventSlim();
            ThreadPool.UnsafeQueueUserWorkItem(static state => state.Set(), ran, preferLocal: false);
            var result = ran.Wait(wait);
            ThreadPool.SetMaxThreads(maxWorkers, maxIo);
            capped = false;
            return result;
        }
        finally
        {
            if (capped)
            {
                ThreadPool.SetMaxThreads(maxWorkers, maxIo);
            }

            stop();
        }
    }
}
