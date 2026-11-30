using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Sessions;

public interface IProcessProbe
{
    /// <summary>
    ///     Whether the process still runs and, when its start is known, is the same process (not a later
    ///     one that got the pid). <paramref name="procStart" /> is Claude Code's own start stamp (a
    ///     FILETIME on Windows); <paramref name="startedAt" /> is when the session started.
    /// </summary>
    bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt);
}

/// <summary>Compares Claude Code's procStart (the process creation FILETIME) with the process.</summary>
public sealed class WindowsProcessProbe : IProcessProbe
{
    private const long StartToleranceTicks = 2 * TimeSpan.TicksPerSecond;

    public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
    {
        var (running, start) = ProcessStart.Read(pid);
        return running && (start is null || procStart is null
                                         || Math.Abs(start.Value.ToFileTimeUtc() - procStart.Value) <=
                                         StartToleranceTicks);
    }
}

/// <summary>
///     macOS and Linux, where the format of procStart is not documented: the process must have started
///     no later than the session did. A process that took over the pid afterwards started later.
/// </summary>
public sealed class PortableProcessProbe : IProcessProbe
{
    private static readonly TimeSpan StartTolerance = TimeSpan.FromSeconds(5);

    public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
    {
        var (running, start) = ProcessStart.Read(pid);
        if (!running || start is null || startedAt is not { } session || session == DateTimeOffset.UnixEpoch)
            return running;

        return new DateTimeOffset(start.Value.ToUniversalTime()) <= session + StartTolerance;
    }
}

public static class ProcessProbes
{
    public static IProcessProbe For(HostOs os)
    {
        return os == HostOs.Windows ? new WindowsProcessProbe() : new PortableProcessProbe();
    }
}

internal static class ProcessStart
{
    /// <summary>Whether the process runs, and its start time when it can be read.</summary>
    public static (bool Running, DateTime? Start) Read(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.HasExited ? (false, null) : (true, process.StartTime);
        }
        catch (ArgumentException)
        {
            return (false, null);
        }
        catch (InvalidOperationException)
        {
            return (false, null);
        }
        catch (Win32Exception)
        {
            // Access denied (e.g. an elevated process): it exists, its start time is unreadable.
            return (true, null);
        }
        catch (NotSupportedException)
        {
            return (true, null);
        }
    }
}