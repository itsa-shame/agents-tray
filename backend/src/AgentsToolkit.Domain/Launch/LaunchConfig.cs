using System.Text;
using System.Text.RegularExpressions;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     A flag a configuration passes to the agent: <c>--model opus</c>, or a switch without a value (<c>--verbose</c>
///     ).
/// </summary>
public sealed record LaunchArgument(string Flag, string? Value)
{
    public bool HasValue => !string.IsNullOrEmpty(Value);
}

/// <summary>An environment variable a configuration sets for the agent's process.</summary>
public sealed record EnvVariable(string Name, string Value);

/// <summary>
///     A named launch configuration of one agent, like an IDE's run configuration: its flags in order and its environment
///     variables. Compared by value.
/// </summary>
public sealed record LaunchConfig(
    string Id,
    string Name,
    IReadOnlyList<LaunchArgument> Arguments,
    IReadOnlyList<EnvVariable> Environment)
{
    /// <summary>A longer name is cut where it is read, and refused where it is edited.</summary>
    public const int MaxNameLength = 40;

    public bool Equals(LaunchConfig? other)
    {
        return other is not null && Id == other.Id && Name == other.Name
               && Arguments.SequenceEqual(other.Arguments) && Environment.SequenceEqual(other.Environment);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Name, Arguments.Count, Environment.Count);
    }
}

/// <summary>
///     One agent's configurations in their order, the agent's default (null = none: a plain launch) and each
///     subscription's
///     own choice (<see cref="Subscriptions" />: a configuration's id, or <see cref="NoneChoice" />; a subscription not
///     listed
///     follows the agent's default).
/// </summary>
public sealed record AgentLaunchConfigs(IReadOnlyList<LaunchConfig> Items, string? DefaultId)
{
    /// <summary>A subscription's choice of no configuration, whatever the agent's default.</summary>
    public const string NoneChoice = "";

    /// <summary>More than this many configurations of one agent in the settings are ignored.</summary>
    public const int MaxItems = 30;

    public static readonly AgentLaunchConfigs None = new([], null);

    public IReadOnlyDictionary<string, string> Subscriptions { get; init; } = new Dictionary<string, string>();

    /// <summary>The machine whose agent these configurations launch; null = this computer.</summary>
    public string? MachineId { get; init; }

    public bool IsEmpty => Items.Count == 0;

    public LaunchConfig? Default => Find(DefaultId);

    public bool Equals(AgentLaunchConfigs? other)
    {
        return other is not null && DefaultId == other.DefaultId && MachineId == other.MachineId
               && Items.SequenceEqual(other.Items)
               && Subscriptions.Count == other.Subscriptions.Count
               && Subscriptions.All(entry =>
                   other.Subscriptions.TryGetValue(entry.Key, out var value) && value == entry.Value);
    }

    public LaunchConfig? Find(string? id)
    {
        return id is null ? null : Items.FirstOrDefault(item => item.Id == id);
    }

    /// <summary>
    ///     The subscription's own choice (an id or <see cref="NoneChoice" />), or null when it follows the agent's
    ///     default.
    /// </summary>
    public string? ChoiceOf(string accountId)
    {
        return Subscriptions.TryGetValue(accountId, out var choice) &&
               (choice == NoneChoice || Find(choice) is not null)
            ? choice
            : null;
    }

    /// <summary>The configuration a launch on the subscription uses: its own choice, else the agent's default; null = none.</summary>
    public LaunchConfig? ForSubscription(string accountId)
    {
        return ChoiceOf(accountId) switch
        {
            null => Default,
            NoneChoice => null,
            var id => Find(id)
        };
    }

    /// <summary>
    ///     The subscription's choice set (an id or <see cref="NoneChoice" />), or cleared with null so it follows the
    ///     default.
    /// </summary>
    public AgentLaunchConfigs WithSubscription(string accountId, string? choice)
    {
        var subscriptions = Subscriptions.Where(entry => entry.Key != accountId)
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        if (choice is not null && (choice == NoneChoice || Find(choice) is not null)) subscriptions[accountId] = choice;

        return this with { Subscriptions = subscriptions };
    }

    public AgentLaunchConfigs Add(LaunchConfig config)
    {
        return this with { Items = [.. Items, config] };
    }

    public AgentLaunchConfigs Replace(LaunchConfig config)
    {
        return this with { Items = Items.Select(item => item.Id == config.Id ? config : item).ToList() };
    }

    /// <summary>Without the configuration; the default and the subscriptions that chose it follow the default again.</summary>
    public AgentLaunchConfigs Remove(string id)
    {
        return new AgentLaunchConfigs(Items.Where(item => item.Id != id).ToList(), DefaultId == id ? null : DefaultId)
        {
            Subscriptions = Subscriptions.Where(entry => entry.Value != id)
                .ToDictionary(entry => entry.Key, entry => entry.Value),
            MachineId = MachineId
        };
    }

    /// <summary>The configuration "New agent" uses; an id of none here means none.</summary>
    public AgentLaunchConfigs WithDefault(string? id)
    {
        return this with { DefaultId = Find(id)?.Id };
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Items.Count, DefaultId);
    }
}

/// <summary>config <c>launchConfigs</c>: every agent's configurations; immutable, compared by value.</summary>
public sealed partial class LaunchConfigs : IEquatable<LaunchConfigs>
{
    public const int MaxIdLength = 32;
    public static readonly LaunchConfigs None = new(new Dictionary<AgentKind, AgentLaunchConfigs>());

    private LaunchConfigs(IReadOnlyDictionary<AgentKind, AgentLaunchConfigs> agents)
    {
        Agents = agents;
    }

    public IReadOnlyDictionary<AgentKind, AgentLaunchConfigs> Agents { get; }

    public bool IsEmpty => Agents.Count == 0;

    public bool Equals(LaunchConfigs? other)
    {
        return other is not null && Agents.Count == other.Agents.Count
                                 && Agents.All(entry =>
                                     other.Agents.TryGetValue(entry.Key, out var value) && value == entry.Value);
    }

    public AgentLaunchConfigs For(AgentKind agent)
    {
        return Agents.GetValueOrDefault(agent, AgentLaunchConfigs.None);
    }

    /// <summary>
    ///     A copy with the agent's configurations replaced. An agent with none stays listed (saved as an empty list), so
    ///     the built-in presets do not come back once its configurations were all removed.
    /// </summary>
    public LaunchConfigs With(AgentKind agent, AgentLaunchConfigs configs)
    {
        return new LaunchConfigs(new Dictionary<AgentKind, AgentLaunchConfigs>(Agents) { [agent] = configs });
    }

    /// <summary>The agents this one does not list yet, taken from <paramref name="defaults" /> (the presets for a new user).</summary>
    public LaunchConfigs FillFrom(LaunchConfigs defaults)
    {
        return defaults.Agents.Where(entry => !Agents.ContainsKey(entry.Key))
            .Aggregate(this, (configs, entry) => configs.With(entry.Key, entry.Value));
    }

    /// <summary>An id made from the name (lower-case letters, digits and dashes), unique among <paramref name="taken" />.</summary>
    public static string NewId(string name, IEnumerable<string> taken)
    {
        var builder = new StringBuilder();
        foreach (var c in name.ToLowerInvariant())
            builder.Append(c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : '-');

        var slug = Dashes().Replace(builder.ToString(), "-").Trim('-');
        slug = slug.Length == 0 ? "config" : slug[..Math.Min(slug.Length, MaxIdLength - 4)].TrimEnd('-');
        var used = taken.ToHashSet(StringComparer.Ordinal);
        var id = slug;
        for (var n = 2; used.Contains(id); n++) id = $"{slug}-{n}";

        return id;
    }

    public static bool IsId(string? id)
    {
        return id is { Length: > 0 and <= MaxIdLength } && IdPattern().IsMatch(id);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as LaunchConfigs);
    }

    public override int GetHashCode()
    {
        return Agents.Count;
    }

    [GeneratedRegex("-{2,}")]
    private static partial Regex Dashes();

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex IdPattern();
}