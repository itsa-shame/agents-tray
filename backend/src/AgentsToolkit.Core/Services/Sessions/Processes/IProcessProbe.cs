namespace AgentsToolkit.Core.Services.Sessions.Processes;

public interface IProcessProbe
{
    /// <summary>
    ///     Whether the process still runs and, when its start is known, is the same process (not a later
    ///     one that got the pid). <paramref name="procStart" /> is Claude Code's own start stamp (a
    ///     FILETIME on Windows); <paramref name="startedAt" /> is when the session started.
    /// </summary>
    bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt);
}