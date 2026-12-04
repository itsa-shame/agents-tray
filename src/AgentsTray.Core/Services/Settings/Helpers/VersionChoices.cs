using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Services.Settings.Helpers;

/// <summary>
///     The versions page's drafted choices: the install each agent should run, and agents whose updates should be frozen
///     (true) or thawed (false). Saved with the rest of the draft; immutable, compared by value.
/// </summary>
public sealed class VersionChoices : IEquatable<VersionChoices>
{
    public static readonly VersionChoices None = new(new Dictionary<AgentKind, string>(),
        new Dictionary<AgentKind, bool>());

    private VersionChoices(IReadOnlyDictionary<AgentKind, string> installs,
        IReadOnlyDictionary<AgentKind, bool> freezes)
    {
        Installs = installs;
        Freezes = freezes;
    }

    public IReadOnlyDictionary<AgentKind, string> Installs { get; }

    public IReadOnlyDictionary<AgentKind, bool> Freezes { get; }

    public bool IsEmpty => Installs.Count == 0 && Freezes.Count == 0;

    public bool Equals(VersionChoices? other)
    {
        return other is not null && Same(Installs, other.Installs) && Same(Freezes, other.Freezes);
    }

    public string? InstallOf(AgentKind agent)
    {
        return Installs.GetValueOrDefault(agent);
    }

    public bool? FreezeOf(AgentKind agent)
    {
        return Freezes.TryGetValue(agent, out var frozen) ? frozen : null;
    }

    public VersionChoices WithInstall(AgentKind agent, string executable)
    {
        return new VersionChoices(Set(Installs, agent, executable), Freezes);
    }

    public VersionChoices WithoutInstall(AgentKind agent)
    {
        return new VersionChoices(Remove(Installs, agent), Freezes);
    }

    public VersionChoices WithFreeze(AgentKind agent, bool frozen)
    {
        return new VersionChoices(Installs, Set(Freezes, agent, frozen));
    }

    public VersionChoices WithoutFreeze(AgentKind agent)
    {
        return new VersionChoices(Installs, Remove(Freezes, agent));
    }

    /// <summary>The choices without installs equal to the saved ones; null when nothing is left.</summary>
    public VersionChoices? Against(AgentVersionPrefs saved)
    {
        var installs = Installs.Where(entry =>
                !string.Equals(saved.For(entry.Key).Install, entry.Value, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        var choices = new VersionChoices(installs, Freezes);
        return choices.IsEmpty ? null : choices;
    }

    /// <summary>The prefs with the chosen installs (the pinned versions follow the freezes, which the shell writes).</summary>
    public AgentVersionPrefs ApplyTo(AgentVersionPrefs prefs)
    {
        return Installs.Aggregate(prefs,
            (current, entry) => current.With(entry.Key, current.For(entry.Key) with { Install = entry.Value }));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as VersionChoices);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Installs.Count, Freezes.Count);
    }

    private static Dictionary<AgentKind, T> Set<T>(IReadOnlyDictionary<AgentKind, T> map, AgentKind agent, T value)
    {
        return new Dictionary<AgentKind, T>(map) { [agent] = value };
    }

    private static Dictionary<AgentKind, T> Remove<T>(IReadOnlyDictionary<AgentKind, T> map, AgentKind agent)
    {
        return map.Where(entry => entry.Key != agent).ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    private static bool Same<T>(IReadOnlyDictionary<AgentKind, T> first, IReadOnlyDictionary<AgentKind, T> second)
    {
        return first.Count == second.Count && first.All(entry =>
            second.TryGetValue(entry.Key, out var value) && EqualityComparer<T>.Default.Equals(value, entry.Value));
    }
}