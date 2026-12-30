namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>
///     The launch methods this machine has (<c>launch.apps</c>), in the order the settings list them: the system's
///     terminal first, then the other terminals, then the IDEs.
/// </summary>
/// <param name="SystemId">
///     The system's terminal (Windows Terminal, macOS Terminal, Linux: Launch › Terminal): the method of a launch while
///     no default is chosen. Listed in <paramref name="Apps" /> even when its program is missing.
/// </param>
public sealed record LaunchAppsSnapshot(IReadOnlyList<LaunchApp> Apps, string SystemId)
{
    public static readonly LaunchAppsSnapshot Empty = new([], LaunchAppIds.WindowsTerminal);

    public LaunchApp? Find(string? id)
    {
        return id is null ? null : Apps.FirstOrDefault(app => app.Id == id);
    }

    /// <summary>The method a launch uses with <paramref name="choice" /> (a subscription's or the default): it, else the system's terminal.</summary>
    public string Resolve(string? choice)
    {
        return choice ?? SystemId;
    }

    public bool Equals(LaunchAppsSnapshot? other)
    {
        return other is not null && SystemId == other.SystemId && Apps.SequenceEqual(other.Apps);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(SystemId, Apps.Count);
    }
}
