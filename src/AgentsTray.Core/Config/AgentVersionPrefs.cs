using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Config;

/// <summary>
/// One agent's choices on the versions page: the install the tray runs (its executable; null = the one the locator
/// picks) and the version its updates were frozen at (null = not frozen by the app), which tells when it moved on anyway.
/// </summary>
public sealed record AgentVersionPref(string? Install, string? Pinned)
{
    public static readonly AgentVersionPref None = new(null, null);

    public bool IsEmpty => Install is null && Pinned is null;
}

/// <summary>config <c>versions</c>: <see cref="AgentVersionPref"/> per agent; immutable, compared by value.</summary>
public sealed class AgentVersionPrefs : IEquatable<AgentVersionPrefs>
{
    public static readonly AgentVersionPrefs None = new(new Dictionary<AgentKind, AgentVersionPref>());

    private readonly IReadOnlyDictionary<AgentKind, AgentVersionPref> _entries;

    private AgentVersionPrefs(IReadOnlyDictionary<AgentKind, AgentVersionPref> entries) => _entries = entries;

    public IReadOnlyDictionary<AgentKind, AgentVersionPref> Entries => _entries;

    public bool IsEmpty => _entries.Count == 0;

    public AgentVersionPref For(AgentKind agent) => _entries.GetValueOrDefault(agent, AgentVersionPref.None);

    /// <summary>A copy with the agent's entry replaced; an empty entry is left out.</summary>
    public AgentVersionPrefs With(AgentKind agent, AgentVersionPref pref)
    {
        var entries = _entries.Where(entry => entry.Key != agent).ToDictionary(entry => entry.Key, entry => entry.Value);
        if (!pref.IsEmpty)
        {
            entries[agent] = pref;
        }

        return new AgentVersionPrefs(entries);
    }

    public bool Equals(AgentVersionPrefs? other) =>
        other is not null && _entries.Count == other._entries.Count
        && _entries.All(entry => other._entries.TryGetValue(entry.Key, out var value) && value == entry.Value);

    public override bool Equals(object? obj) => Equals(obj as AgentVersionPrefs);

    public override int GetHashCode() => _entries.Aggregate(0, (hash, entry) => hash ^ HashCode.Combine(entry.Key, entry.Value));
}
