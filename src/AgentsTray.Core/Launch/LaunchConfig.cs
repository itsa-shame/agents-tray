using System.Text;
using System.Text.RegularExpressions;
using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>A flag a configuration passes to the agent: <c>--model opus</c>, or a switch without a value (<c>--verbose</c>).</summary>
public sealed record LaunchArgument(string Flag, string? Value)
{
    public bool HasValue => !string.IsNullOrEmpty(Value);
}

/// <summary>An environment variable a configuration sets for the agent's process.</summary>
public sealed record EnvVariable(string Name, string Value);

/// <summary>
/// A named launch configuration of one agent, like an IDE's run configuration: its flags in order and its environment
/// variables. Compared by value.
/// </summary>
public sealed record LaunchConfig(string Id, string Name, IReadOnlyList<LaunchArgument> Arguments, IReadOnlyList<EnvVariable> Environment)
{
    public bool Equals(LaunchConfig? other) =>
        other is not null && Id == other.Id && Name == other.Name
        && Arguments.SequenceEqual(other.Arguments) && Environment.SequenceEqual(other.Environment);

    public override int GetHashCode() => HashCode.Combine(Id, Name, Arguments.Count, Environment.Count);
}

/// <summary>
/// One agent's configurations in their order, the agent's default (null = none: a plain launch) and each subscription's
/// own choice (<see cref="Subscriptions"/>: a configuration's id, or <see cref="NoneChoice"/>; a subscription not listed
/// follows the agent's default).
/// </summary>
public sealed record AgentLaunchConfigs(IReadOnlyList<LaunchConfig> Items, string? DefaultId)
{
    public static readonly AgentLaunchConfigs None = new([], null);

    /// <summary>A subscription's choice of no configuration, whatever the agent's default.</summary>
    public const string NoneChoice = "";

    public IReadOnlyDictionary<string, string> Subscriptions { get; init; } = new Dictionary<string, string>();

    /// <summary>More than this many configurations of one agent in config.json are ignored.</summary>
    public const int MaxItems = 30;

    public bool IsEmpty => Items.Count == 0;

    public LaunchConfig? Default => Find(DefaultId);

    public LaunchConfig? Find(string? id) => id is null ? null : Items.FirstOrDefault(item => item.Id == id);

    /// <summary>The subscription's own choice (an id or <see cref="NoneChoice"/>), or null when it follows the agent's default.</summary>
    public string? ChoiceOf(string accountId) =>
        Subscriptions.TryGetValue(accountId, out var choice) && (choice == NoneChoice || Find(choice) is not null) ? choice : null;

    /// <summary>The configuration a launch on the subscription uses: its own choice, else the agent's default; null = none.</summary>
    public LaunchConfig? ForSubscription(string accountId) => ChoiceOf(accountId) switch
    {
        null => Default,
        NoneChoice => null,
        var id => Find(id),
    };

    /// <summary>The subscription's choice set (an id or <see cref="NoneChoice"/>), or cleared with null so it follows the default.</summary>
    public AgentLaunchConfigs WithSubscription(string accountId, string? choice)
    {
        var subscriptions = Subscriptions.Where(entry => entry.Key != accountId).ToDictionary(entry => entry.Key, entry => entry.Value);
        if (choice is not null && (choice == NoneChoice || Find(choice) is not null))
        {
            subscriptions[accountId] = choice;
        }

        return this with { Subscriptions = subscriptions };
    }

    public AgentLaunchConfigs Add(LaunchConfig config) => this with { Items = [.. Items, config] };

    public AgentLaunchConfigs Replace(LaunchConfig config) =>
        this with { Items = Items.Select(item => item.Id == config.Id ? config : item).ToList() };

    /// <summary>Without the configuration; the default and the subscriptions that chose it follow the default again.</summary>
    public AgentLaunchConfigs Remove(string id) =>
        new(Items.Where(item => item.Id != id).ToList(), DefaultId == id ? null : DefaultId)
        {
            Subscriptions = Subscriptions.Where(entry => entry.Value != id).ToDictionary(entry => entry.Key, entry => entry.Value),
        };

    /// <summary>The configuration "New agent" uses; an id of none here means none.</summary>
    public AgentLaunchConfigs WithDefault(string? id) => this with { DefaultId = Find(id)?.Id };

    public bool Equals(AgentLaunchConfigs? other) =>
        other is not null && DefaultId == other.DefaultId && Items.SequenceEqual(other.Items)
        && Subscriptions.Count == other.Subscriptions.Count
        && Subscriptions.All(entry => other.Subscriptions.TryGetValue(entry.Key, out var value) && value == entry.Value);

    public override int GetHashCode() => HashCode.Combine(Items.Count, DefaultId);
}

/// <summary>config <c>launchConfigs</c>: every agent's configurations; immutable, compared by value.</summary>
public sealed partial class LaunchConfigs : IEquatable<LaunchConfigs>
{
    public static readonly LaunchConfigs None = new(new Dictionary<AgentKind, AgentLaunchConfigs>());

    public const int MaxIdLength = 32;

    private readonly IReadOnlyDictionary<AgentKind, AgentLaunchConfigs> _agents;

    private LaunchConfigs(IReadOnlyDictionary<AgentKind, AgentLaunchConfigs> agents) => _agents = agents;

    public IReadOnlyDictionary<AgentKind, AgentLaunchConfigs> Agents => _agents;

    public bool IsEmpty => _agents.Count == 0;

    public AgentLaunchConfigs For(AgentKind agent) => _agents.GetValueOrDefault(agent, AgentLaunchConfigs.None);

    /// <summary>
    /// A copy with the agent's configurations replaced. An agent with none stays listed (saved as an empty list), so
    /// the built-in presets do not come back once its configurations were all removed.
    /// </summary>
    public LaunchConfigs With(AgentKind agent, AgentLaunchConfigs configs) =>
        new(new Dictionary<AgentKind, AgentLaunchConfigs>(_agents) { [agent] = configs });

    /// <summary>The agents this one does not list yet, taken from <paramref name="defaults"/> (the presets for a new user).</summary>
    public LaunchConfigs FillFrom(LaunchConfigs defaults) =>
        defaults._agents.Where(entry => !_agents.ContainsKey(entry.Key)).Aggregate(this, (configs, entry) => configs.With(entry.Key, entry.Value));

    /// <summary>An id made from the name (lower-case letters, digits and dashes), unique among <paramref name="taken"/>.</summary>
    public static string NewId(string name, IEnumerable<string> taken)
    {
        var builder = new StringBuilder();
        foreach (var c in name.ToLowerInvariant())
        {
            builder.Append(c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : '-');
        }

        var slug = Dashes().Replace(builder.ToString(), "-").Trim('-');
        slug = slug.Length == 0 ? "config" : slug[..Math.Min(slug.Length, MaxIdLength - 4)].TrimEnd('-');
        var used = taken.ToHashSet(StringComparer.Ordinal);
        var id = slug;
        for (var n = 2; used.Contains(id); n++)
        {
            id = $"{slug}-{n}";
        }

        return id;
    }

    public static bool IsId(string? id) => id is { Length: > 0 and <= MaxIdLength } && IdPattern().IsMatch(id);

    public bool Equals(LaunchConfigs? other) =>
        other is not null && _agents.Count == other._agents.Count
        && _agents.All(entry => other._agents.TryGetValue(entry.Key, out var value) && value == entry.Value);

    public override bool Equals(object? obj) => Equals(obj as LaunchConfigs);

    public override int GetHashCode() => _agents.Count;

    [GeneratedRegex("-{2,}")]
    private static partial Regex Dashes();

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex IdPattern();
}
