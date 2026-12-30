using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>
///     The launch methods as the launch service uses them: the scan (kept for a few seconds, so a launch right after the
///     settings page asked reads no folders again), the IDE launches' passes and the helpers' installer.
/// </summary>
/// <param name="scan">What a scan finds instead of the machine's apps (a screenshot run's made-up ones); null = the scanner.</param>
public sealed class LaunchApps(
    LaunchAppScanner scanner,
    IdeLaunchPasses passes,
    IdeHelperInstaller installer,
    Func<IReadOnlyList<FoundApp>>? scan = null)
{
    public LaunchAppScanner Scanner { get; } = scanner;

    public IdeLaunchPasses Passes { get; } = passes;

    public IdeHelperInstaller Installer { get; } = installer;

    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(3);

    private readonly Lock _gate = new();
    private (IReadOnlyList<FoundApp> Apps, DateTime At)? _last;

    /// <summary>The apps found; <paramref name="fresh" /> scans again whatever the last scan's age.</summary>
    public IReadOnlyList<FoundApp> Scan(bool fresh = false)
    {
        lock (_gate)
        {
            if (!fresh && _last is { } last && DateTime.UtcNow - last.At < Fresh) return last.Apps;
        }

        var apps = scan?.Invoke() ?? Scanner.Scan();
        lock (_gate)
        {
            _last = (apps, DateTime.UtcNow);
        }

        return apps;
    }

    public FoundApp? Find(string appId, bool fresh = false)
    {
        return Scan(fresh).FirstOrDefault(found => found.App.Id == appId);
    }

    public LaunchAppsSnapshot Snapshot(bool fresh = false)
    {
        return Scanner.Snapshot(Scan(fresh));
    }
}
