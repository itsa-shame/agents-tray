using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static AgentsToolkit.Cli.Runner.Windows.RunnerNativeMethods;

namespace AgentsToolkit.Cli.Runner.Windows;

/// <summary>
///     A job object that holds a session: the runner puts itself in it before it starts the agent, so every process the
///     agent starts, and theirs, is in it from its first instruction, orphans too. A process that asks to break away
///     (CREATE_BREAKAWAY_FROM_JOB) may, as it would outside the job; closing the job ends nothing.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class JobObject : IDisposable
{
    private const int InitialIdCapacity = 256;

    private readonly SafeJobHandle _handle;

    private JobObject(SafeJobHandle handle)
    {
        _handle = handle;
    }

    public void Dispose()
    {
        _handle.Dispose();
    }

    /// <exception cref="Win32Exception">The job could not be made.</exception>
    public static JobObject Create()
    {
        var handle = CreateJobObject(0, null);
        if (handle.IsInvalid) throw new Win32Exception(Marshal.GetLastPInvokeError());

        var limits = new JobObjectExtendedLimit { LimitFlags = JobObjectLimitBreakawayOk };
        if (SetInformationJobObject(handle, JobObjectExtendedLimitInformation, ref limits,
                (uint)Marshal.SizeOf<JobObjectExtendedLimit>()))
            return new JobObject(handle);

        var error = Marshal.GetLastPInvokeError();
        handle.Dispose();
        throw new Win32Exception(error);
    }

    /// <exception cref="Win32Exception">The process could not be put in the job.</exception>
    public void AssignCurrentProcess()
    {
        if (!AssignProcessToJobObject(_handle, GetCurrentProcess()))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    /// <summary>Whether the process is in this job; false when it is gone or cannot be opened.</summary>
    public bool Contains(int pid)
    {
        using var process = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        return !process.IsInvalid && IsProcessInJob(process, _handle, out var inJob) && inJob;
    }

    /// <summary>The processes in the job now.</summary>
    /// <exception cref="Win32Exception">The job could not be read.</exception>
    public IReadOnlyList<int> ProcessIds()
    {
        for (var capacity = InitialIdCapacity;; capacity *= 2)
        {
            // JOBOBJECT_BASIC_PROCESS_ID_LIST: two DWORD counts, then ULONG_PTR ids.
            var buffer = new byte[8 + capacity * IntPtr.Size];
            if (QueryInformationJobObject(_handle, JobObjectBasicProcessIdList, buffer, (uint)buffer.Length, out _))
            {
                var count = BitConverter.ToInt32(buffer, 4);
                var ids = new int[count];
                for (var i = 0; i < count; i++) ids[i] = (int)BitConverter.ToInt64(buffer, 8 + i * IntPtr.Size);
                return ids;
            }

            var error = Marshal.GetLastPInvokeError();
            if (error != ErrorMoreData) throw new Win32Exception(error);
        }
    }

    /// <summary>Ends a process; false when it was gone already or could not be ended.</summary>
    public static bool Terminate(int pid, uint exitCode)
    {
        using var process = OpenProcess(ProcessTerminate, false, pid);
        return !process.IsInvalid && TerminateProcess(process, exitCode);
    }
}
