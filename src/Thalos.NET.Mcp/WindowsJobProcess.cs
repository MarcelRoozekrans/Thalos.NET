using System.ComponentModel;
using System.Globalization;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Thalos.Mcp;

/// <summary>
/// A stdio server on Windows, created inside its own job object, so the server and every process it starts belong to
/// the job from their first instruction (Thalos.NET issue 192).
/// </summary>
/// <remarks>
/// <para>
/// The process is created with <c>CreateProcessW</c> and <c>PROC_THREAD_ATTRIBUTE_JOB_LIST</c>, so there is no moment in
/// which it, or a child it starts early, is outside the job. The job has <c>JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE</c> and
/// no breakaway limit: no process of the tree can leave it, and closing its handle, including when the host itself
/// exits, kills whatever is still in it. Only the three pipe ends of the server's standard streams are inherited,
/// through <c>PROC_THREAD_ATTRIBUTE_HANDLE_LIST</c>, so a server started concurrently does not keep another's pipes open.
/// </para>
/// <para>
/// The pipes are named pipes whose ends in this process are overlapped, so a read that waits for a silent server holds
/// no thread. An idle server writes nothing until its next request, and a read of an anonymous pipe, which is
/// synchronous, would block a thread-pool thread for all that time. The server's ends are ordinary synchronous handles.
/// </para>
/// <para>
/// A stop needs no process listing and has no process-id reuse window: <see cref="Kill"/> terminates the job, and
/// <see cref="WaitForTreeExitAsync"/> waits until the job reports no active process and every member it opened has
/// signalled. A process handle signals once the process has exited and closed its handles, its working directory among
/// them; the job's active count drops slightly earlier, during the exit, so members are opened, and checked with
/// <c>IsProcessInJob</c>, from the job's own process list before the kill and while they terminate. A process id that
/// was reused cannot pass that check, and an id that can no longer be opened belongs to a process already gone.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsJobProcess : StdioServerProcess
{
    private const uint ExtendedStartupInfoPresent = 0x0008_0000;
    private const uint CreateUnicodeEnvironment = 0x0000_0400;
    private const uint CreateNoWindow = 0x0800_0000;
    private const uint StartfUseStdHandles = 0x0000_0100;
    private const uint JobObjectLimitKillOnJobClose = 0x2000;
    private const int JobObjectBasicAccountingInformation = 1;
    private const int JobObjectBasicProcessIdList = 3;
    private const int JobObjectExtendedLimitInformation = 9;
    private const uint Synchronize = 0x0010_0000;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ErrorMoreData = 234;
    private const uint GenericRead = 0x8000_0000;
    private const uint GenericWrite = 0x4000_0000;
    private const uint FileReadAttributes = 0x0080;
    private const uint FileWriteAttributes = 0x0100;
    private const uint OpenExisting = 3;
    private const int PipeBufferSize = 4096;
    private static readonly nint ProcThreadAttributeHandleList = 0x0002_0002;
    private static readonly nint ProcThreadAttributeJobList = 0x0002_000D;
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(15);

    private readonly SafeJobHandle _job;
    private readonly ProcessWaitHandle _process;
    private readonly NamedPipeServerStream _input;
    private readonly NamedPipeServerStream _output;
    private readonly NamedPipeServerStream _error;
    private readonly Dictionary<int, ProcessWaitHandle> _members = [];
    private readonly Lock _membersSync = new();

    private WindowsJobProcess(
        SafeJobHandle job, SafeWaitHandle process, int id, NamedPipeServerStream input, NamedPipeServerStream output, NamedPipeServerStream error)
    {
        _job = job;
        _process = new ProcessWaitHandle(process, id);
        Id = id;
        _input = input;
        _output = output;
        _error = error;
    }

    /// <inheritdoc />
    public override int Id { get; }

    /// <inheritdoc />
    public override Stream StandardInput => _input;

    /// <inheritdoc />
    public override Stream StandardOutput => _output;

    /// <inheritdoc />
    public override Stream StandardError => _error;

    /// <summary>Starts <paramref name="launch"/> inside a new job object.</summary>
    public static new unsafe WindowsJobProcess Start(StdioServerLaunch launch)
    {
        var workingDirectory = Path.GetFullPath(launch.WorkingDirectory ?? System.Environment.CurrentDirectory);
        var (application, commandLine) = WindowsCommandLine.Build(
            launch.Command, launch.Arguments, workingDirectory, launch.Environment, System.Environment.SystemDirectory, File.Exists);
        var environmentBlock = WindowsCommandLine.EnvironmentBlock(launch.Environment);

        var job = CreateJob();
        NamedPipeServerStream? input = null, output = null, error = null;
        SafeFileHandle? childInput = null, childOutput = null, childError = null;
        try
        {
            (input, childInput) = Pipe(parentWrites: true);
            (output, childOutput) = Pipe(parentWrites: false);
            (error, childError) = Pipe(parentWrites: false);

            var (process, id) = CreateProcess(application, commandLine, environmentBlock, workingDirectory, job, childInput, childOutput, childError);
            return new WindowsJobProcess(job, process, id, input, output, error);
        }
        catch
        {
            job.Dispose(); // kills a process that was created before a later step failed
            input?.Dispose();
            output?.Dispose();
            error?.Dispose();
            throw;
        }
        finally
        {
            // The child's ends: the child has its own copies once it is created, and keeping ours would hide its exit
            // from the reader of its output.
            childInput?.Dispose();
            childOutput?.Dispose();
            childError?.Dispose();
        }
    }

    /// <inheritdoc />
    public override void CloseStandardInput()
    {
        try
        {
            OpenMembers(); // while they still run, so their exit can be waited for whichever way they end
        }
        finally
        {
            _input.Dispose();
        }
    }

    /// <inheritdoc />
    public override async Task<bool> WaitForExitAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (ActiveProcesses() > 0)
        {
            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(PollInterval).ConfigureAwait(false);
        }

        return true;
    }

    /// <inheritdoc />
    public override void Kill()
    {
        OpenMembers();
        ThrowIfFailed(TerminateJobObject(_job, 1));
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<int>> WaitForTreeExitAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (ActiveProcesses() > 0 && DateTime.UtcNow < deadline)
        {
            OpenMembers(); // a member still terminating is listed until its exit is reported; hold it to wait for its handles
            await Task.Delay(PollInterval).ConfigureAwait(false);
        }

        List<ProcessWaitHandle> members;
        lock (_membersSync)
        {
            members = [.. _members.Values];
        }

        var stillRunning = new List<int>();
        if (!await WaitAsync(_process, deadline).ConfigureAwait(false))
        {
            stillRunning.Add(Id);
        }

        foreach (var member in members)
        {
            if (member.Pid != Id && !await WaitAsync(member, deadline).ConfigureAwait(false))
            {
                stillRunning.Add(member.Pid);
            }
        }

        if (stillRunning.Count == 0 && ActiveProcesses() > 0)
        {
            stillRunning.Add(Id); // the job still counts a process the wait did not see; the server's id names the tree
        }

        return stillRunning;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _input.Dispose();
        _output.Dispose();
        _error.Dispose();
        _process.Dispose();
        lock (_membersSync)
        {
            foreach (var member in _members.Values)
            {
                member.Dispose();
            }

            _members.Clear();
        }

        _job.Dispose(); // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE: anything still in the job is killed
    }

    /// <summary>Opens every process the job lists that is not open yet and is still a member once opened.</summary>
    private void OpenMembers()
    {
        foreach (var pid in ListedProcessIds())
        {
            lock (_membersSync)
            {
                if (_members.ContainsKey(pid))
                {
                    continue;
                }
            }

            var handle = OpenProcess(Synchronize | ProcessQueryLimitedInformation, inheritHandle: false, (uint)pid);
            if (handle.IsInvalid || !IsProcessInJob(handle, _job, out var inJob) || !inJob)
            {
                handle.Dispose(); // gone, or its id was already reused by a process outside the job
                continue;
            }

            lock (_membersSync)
            {
                if (!_members.TryAdd(pid, new ProcessWaitHandle(handle, pid)))
                {
                    handle.Dispose();
                }
            }
        }
    }

    private unsafe uint ActiveProcesses()
    {
        BasicAccountingInformation info;
        ThrowIfFailed(QueryInformationJobObject(_job, JobObjectBasicAccountingInformation, &info, (uint)sizeof(BasicAccountingInformation), null));
        return info.ActiveProcesses;
    }

    /// <summary>The ids the job lists: its processes whose exit has not been reported yet.</summary>
    private unsafe List<int> ListedProcessIds()
    {
        for (var capacity = 16; ; capacity *= 2)
        {
            var size = (sizeof(uint) * 2) + (capacity * sizeof(nuint));
            var buffer = new byte[size];
            fixed (byte* list = buffer)
            {
                if (!QueryInformationJobObject(_job, JobObjectBasicProcessIdList, list, (uint)size, null))
                {
                    var error = Marshal.GetLastPInvokeError();
                    if (error == ErrorMoreData)
                    {
                        continue;
                    }

                    throw new Win32Exception(error);
                }

                var count = ((uint*)list)[1];
                if (count < ((uint*)list)[0] && capacity < 65536)
                {
                    continue; // more were assigned than fit
                }

                var ids = (nuint*)(list + (sizeof(uint) * 2));
                var result = new List<int>((int)count);
                for (var i = 0; i < count; i++)
                {
                    result.Add((int)ids[i]);
                }

                return result;
            }
        }
    }

    private static async Task<bool> WaitAsync(WaitHandle process, DateTime deadline)
    {
        var left = deadline - DateTime.UtcNow;
        var exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var registration = ThreadPool.RegisterWaitForSingleObject(
            process, static (state, timedOut) => ((TaskCompletionSource<bool>)state!).TrySetResult(!timedOut), exited,
            left > TimeSpan.Zero ? left : TimeSpan.Zero, executeOnlyOnce: true);
        try
        {
            return await exited.Task.ConfigureAwait(false);
        }
        finally
        {
            registration.Unregister(null);
        }
    }

    private static unsafe SafeJobHandle CreateJob()
    {
        var job = CreateJobObjectW(0, null);
        try
        {
            ThrowIfFailed(!job.IsInvalid);
            var limits = default(ExtendedLimitInformation);
            limits.BasicLimitInformation.LimitFlags = JobObjectLimitKillOnJobClose;
            ThrowIfFailed(SetInformationJobObject(job, JobObjectExtendedLimitInformation, &limits, (uint)sizeof(ExtendedLimitInformation)));
            return job;
        }
        catch
        {
            job.Dispose();
            throw;
        }
    }

    /// <summary>
    /// A pipe for one standard stream. This process's end is an overlapped named pipe that only this process created and
    /// only the current user can connect to; the child's end is an inheritable synchronous handle to the same pipe.
    /// </summary>
    private static (NamedPipeServerStream Parent, SafeFileHandle Child) Pipe(bool parentWrites)
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"thalos-mcp-{System.Environment.ProcessId}-{Guid.NewGuid():N}");
        var parent = new NamedPipeServerStream(
            name, parentWrites ? PipeDirection.Out : PipeDirection.In, maxNumberOfServerInstances: 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, PipeBufferSize, PipeBufferSize);
        try
        {
            var attributes = new SecurityAttributes { Length = (uint)Marshal.SizeOf<SecurityAttributes>(), InheritHandle = 1 };
            var child = CreateFileW(
                @"\\.\pipe\" + name,
                parentWrites ? GenericRead | FileWriteAttributes : GenericWrite | FileReadAttributes,
                share: 0,
                ref attributes,
                OpenExisting,
                flags: 0,
                template: 0);
            if (child.IsInvalid)
            {
                var lastError = Marshal.GetLastPInvokeError();
                child.Dispose();
                throw new Win32Exception(lastError);
            }

            parent.WaitForConnection(); // returns at once: the child's end is connected already
            return (parent, child);
        }
        catch
        {
            parent.Dispose();
            throw;
        }
    }

    private static unsafe (SafeWaitHandle Process, int Id) CreateProcess(
        string application, string commandLine, string environmentBlock, string workingDirectory, SafeJobHandle job,
        SafeFileHandle input, SafeFileHandle output, SafeFileHandle error)
    {
        var addRefs = new List<SafeHandle>();
        try
        {
            foreach (var handle in new SafeHandle[] { job, input, output, error })
            {
                var added = false;
                handle.DangerousAddRef(ref added);
                addRefs.Add(handle);
            }

            var inherited = stackalloc nint[] { input.DangerousGetHandle(), output.DangerousGetHandle(), error.DangerousGetHandle() };
            var jobs = stackalloc nint[] { job.DangerousGetHandle() };

            return CreateProcess(application, commandLine, environmentBlock, workingDirectory, inherited, jobs);
        }
        finally
        {
            foreach (var handle in addRefs)
            {
                handle.DangerousRelease();
            }
        }
    }

    /// <summary><c>CreateProcessW</c> with exactly <paramref name="inherited"/> inherited, the standard streams in that order, inside <paramref name="jobs"/>.</summary>
    private static unsafe (SafeWaitHandle Process, int Id) CreateProcess(
        string application, string commandLine, string environmentBlock, string workingDirectory, nint* inherited, nint* jobs)
    {
        nint size = 0;
        _ = InitializeProcThreadAttributeList(0, 2, 0, ref size);
        var attributeList = Marshal.AllocHGlobal(size);
        try
        {
            ThrowIfFailed(InitializeProcThreadAttributeList(attributeList, 2, 0, ref size));
            try
            {
                ThrowIfFailed(UpdateProcThreadAttribute(attributeList, 0, ProcThreadAttributeHandleList, inherited, 3 * sizeof(nint), 0, 0));
                ThrowIfFailed(UpdateProcThreadAttribute(attributeList, 0, ProcThreadAttributeJobList, jobs, sizeof(nint), 0, 0));

                var startup = default(StartupInfoEx);
                startup.StartupInfo.Size = (uint)sizeof(StartupInfoEx);
                startup.StartupInfo.Flags = StartfUseStdHandles;
                startup.StartupInfo.StdInput = inherited[0];
                startup.StartupInfo.StdOutput = inherited[1];
                startup.StartupInfo.StdError = inherited[2];
                startup.AttributeList = attributeList;

                var line = (commandLine + '\0').ToCharArray(); // CreateProcessW may write to its command line
                fixed (char* applicationName = application)
                fixed (char* lineBuffer = line)
                fixed (char* environment = environmentBlock)
                fixed (char* directory = workingDirectory)
                {
                    ThrowIfFailed(CreateProcessW(
                        applicationName, lineBuffer, 0, 0, inheritHandles: 1,
                        ExtendedStartupInfoPresent | CreateUnicodeEnvironment | CreateNoWindow,
                        environment, directory, &startup, out var info));

                    CloseHandle(info.Thread);
                    return (new SafeWaitHandle(info.Process, ownsHandle: true), (int)info.ProcessId);
                }
            }
            finally
            {
                DeleteProcThreadAttributeList(attributeList);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(attributeList);
        }
    }

    /// <summary>Throws the last Win32 error when <paramref name="succeeded"/> is false: every call above reports failure that way.</summary>
    /// <exception cref="Win32Exception">The call failed.</exception>
    private static void ThrowIfFailed(bool succeeded)
    {
        if (!succeeded)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeJobHandle CreateJobObjectW(nint attributes, string? name);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool SetInformationJobObject(SafeJobHandle job, int infoClass, void* info, uint length);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryInformationJobObject(SafeJobHandle job, int infoClass, void* info, uint length, uint* returnLength);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateJobObject(SafeJobHandle job, uint exitCode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessInJob(SafeWaitHandle process, SafeJobHandle job, [MarshalAs(UnmanagedType.Bool)] out bool result);

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFileW(
        string name, uint access, uint share, ref SecurityAttributes attributes, uint creation, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool InitializeProcThreadAttributeList(nint list, int count, int flags, ref nint size);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool UpdateProcThreadAttribute(nint list, uint flags, nint attribute, void* value, nint size, nint previous, nint returnSize);

    [LibraryImport("kernel32.dll")]
    private static partial void DeleteProcThreadAttributeList(nint list);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool CreateProcessW(
        char* application, char* commandLine, nint processAttributes, nint threadAttributes, int inheritHandles, uint flags,
        char* environment, char* currentDirectory, StartupInfoEx* startupInfo, out ProcessInformation processInformation);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial SafeWaitHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    /// <summary>A process handle as a <see cref="WaitHandle"/>, which signals once the process has exited and closed its handles.</summary>
    private sealed class ProcessWaitHandle : WaitHandle
    {
        public ProcessWaitHandle(SafeWaitHandle handle, int pid)
        {
            SafeWaitHandle = handle;
            Pid = pid;
        }

        public int Pid { get; }
    }

    private sealed class SafeJobHandle() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
    {
        protected override bool ReleaseHandle() => CloseHandle(handle);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public uint Length;
        public nint SecurityDescriptor;
        public int InheritHandle;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public uint Size;
        public nint Reserved;
        public nint Desktop;
        public nint Title;
        public uint X;
        public uint Y;
        public uint XSize;
        public uint YSize;
        public uint XCountChars;
        public uint YCountChars;
        public uint FillAttribute;
        public uint Flags;
        public ushort ShowWindow;
        public ushort Reserved2Size;
        public nint Reserved2;
        public nint StdInput;
        public nint StdOutput;
        public nint StdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfoEx
    {
        public StartupInfo StartupInfo;
        public nint AttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public nint Process;
        public nint Thread;
        public uint ProcessId;
        public uint ThreadId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimitInformation
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimitInformation
    {
        public BasicLimitInformation BasicLimitInformation;
        public IoCounters IoInfo;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicAccountingInformation
    {
        public long TotalUserTime;
        public long TotalKernelTime;
        public long ThisPeriodTotalUserTime;
        public long ThisPeriodTotalKernelTime;
        public uint TotalPageFaultCount;
        public uint TotalProcesses;
        public uint ActiveProcesses;
        public uint TotalTerminatedProcesses;
    }
}
