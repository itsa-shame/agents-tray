namespace AgentsToolkit.Core.Services.Sessions.Processes;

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