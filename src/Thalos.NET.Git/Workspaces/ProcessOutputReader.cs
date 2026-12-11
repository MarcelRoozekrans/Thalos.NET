using System.Diagnostics;

namespace Thalos.Git.Workspaces;

/// <summary>
/// Reads a started process's redirected standard output and standard error line by line, each on a thread of its own.
/// </summary>
/// <remarks>
/// On Windows, <see cref="Process"/> redirects through synchronous anonymous pipes, so the reads that
/// <see cref="Process.BeginOutputReadLine"/> and <see cref="Process.BeginErrorReadLine"/> issue each block a
/// thread-pool thread until the process writes or exits. A child that stays silent, such as a build between two lines or
/// a fetch from a slow remote, then holds two pool threads for as long as it is silent; a few of them starve the pool
/// on a machine whose CPU is saturated, where the pool adds no threads. A dedicated thread per stream holds no pool
/// thread. Unlike the <c>Begin...ReadLine</c> reads, these are not waited for by <see cref="Process.WaitForExitAsync"/>:
/// a caller that needs every line waits for <see cref="Completion"/> as well. Each thread disposes its stream once the
/// stream ends: a stream read this way is the caller's to close, and disposing the <see cref="Process"/> does not.
/// </remarks>
internal sealed class ProcessOutputReader
{
    private readonly TaskCompletionSource _output = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _error = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ProcessOutputReader()
    {
    }

    /// <summary>Completes once both streams have ended, which is when the process and every process that inherited them closed them.</summary>
    public Task Completion => Task.WhenAll(_output.Task, _error.Task);

    /// <summary>
    /// Starts reading <paramref name="process"/>'s standard output into <paramref name="onOutput"/> and its standard error
    /// into <paramref name="onError"/>, one line per call, each stream from one thread, so the calls for one stream never
    /// overlap. The process must have been started with both streams redirected.
    /// </summary>
    public static ProcessOutputReader Start(Process process, Action<string> onOutput, Action<string> onError)
    {
        ArgumentNullException.ThrowIfNull(process);
        var reader = new ProcessOutputReader();
        StartThread(process.StandardOutput, onOutput, reader._output, "Thalos process stdout");
        StartThread(process.StandardError, onError, reader._error, "Thalos process stderr");
        return reader;
    }

    private static void StartThread(StreamReader stream, Action<string> onLine, TaskCompletionSource ended, string name)
    {
        var thread = new Thread(() =>
        {
            try
            {
                while (stream.ReadLine() is { } line)
                {
                    onLine(line);
                }
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                // the process was disposed under the read: the stream has ended for this reader
            }
            finally
            {
                stream.Dispose();
                ended.TrySetResult();
            }
        })
        {
            IsBackground = true, // a blocking pipe read on its own thread, not a thread-pool thread
            Name = name,
        };
        thread.Start();
    }
}
