namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>
///     What the setup stand-ins changed on a fake server (<c>state.json</c>, written by them, read by the harness): the
///     install record, the service user, linger, the root helper and its rule, the packages added, the build that is
///     <c>current</c>, the agents installed, the jobs that finished (a step tried again with the same token follows its
///     job) and how often each step's session was cut so far.
/// </summary>
public sealed record ServerState
{
    public InstallRecordState? Record { get; init; }

    public bool ServiceUser { get; init; }

    public bool Linger { get; init; }

    /// <summary>The root helper and its sudoers rule are in place.</summary>
    public bool Helper { get; init; }

    /// <summary>The packages setup installed (they are no longer missing).</summary>
    public IReadOnlyList<string> Packages { get; init; } = [];

    /// <summary>The build <c>~/.local/lib/agents-toolkit/current</c> names; null before an upload.</summary>
    public string? Build { get; init; }

    public IReadOnlyDictionary<string, string> Agents { get; init; } = new Dictionary<string, string>();

    /// <summary>Jobs by token: their exit code once done.</summary>
    public IReadOnlyDictionary<string, int> Jobs { get; init; } = new Dictionary<string, int>();

    /// <summary>Per step, the sessions cut so far (<see cref="ScenarioStep.CutTimes" />).</summary>
    public IReadOnlyDictionary<string, int> Cuts { get; init; } = new Dictionary<string, int>();
}
