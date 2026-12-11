using System.ComponentModel;
using System.Diagnostics;

namespace Thalos.Tests;

/// <summary>
/// A process a test saw running, identified by its id and its start time. A later check of the id alone can find a
/// different process: Windows hands a freed id to the next process within milliseconds, and the test run starts
/// processes in parallel, so "the id still runs" does not mean "the tracked process still runs".
/// </summary>
/// <param name="Id">The process id.</param>
/// <param name="StartTime">When the process with that id started, read while it ran.</param>
internal readonly record struct TrackedProcess(int Id, DateTime StartTime)
{
    /// <summary>Tracks the process that has <paramref name="id"/> now; call it while that process is known to run.</summary>
    /// <exception cref="ArgumentException">No process has that id.</exception>
    public static TrackedProcess Of(int id)
    {
        using var process = Process.GetProcessById(id);
        return new TrackedProcess(id, process.StartTime);
    }

    /// <summary>Whether the tracked process still runs: a process has its id, has not exited, and started when it did.</summary>
    public bool IsRunning
    {
        get
        {
            try
            {
                using var process = Process.GetProcessById(Id);
                return !process.HasExited && process.StartTime == StartTime;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                return false; // no process has the id, it exited while being read, or it belongs to another user
            }
        }
    }
}
