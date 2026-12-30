namespace AgentsToolkit.Core.Services.Sessions.Processes;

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