using System.Text.Json.Serialization;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Protocol.Json;

/// <summary>The wire shapes of Domain's immutable collections, each built back through the collection's own methods.</summary>
public static class DomainWire
{
    public static IReadOnlyList<JsonConverter> Converters { get; } =
    [
        new WireConverter<TileLooks, Dictionary<string, TileLook>>(
            looks => looks.Entries.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal),
            wire => wire.Aggregate(TileLooks.None, (looks, entry) => looks.With(entry.Key, entry.Value))),
        new WireConverter<HistoryFolders, HistoryFoldersWire>(
            folders => new HistoryFoldersWire(folders.Pinned, folders.Hidden),
            wire => new HistoryFolders(wire.Pinned ?? [], wire.Hidden ?? [])),
        new WireConverter<PinnedSessions, List<PinnedSession>>(
            pins => pins.Items.ToList(),
            wire => new PinnedSessions(wire)),
        new WireConverter<HiddenFolders, List<string>>(
            hidden => hidden.Folders.ToList(),
            wire => new HiddenFolders(wire)),
        new WireConverter<TelemetryChoices, List<string>>(
            telemetry => telemetry.Allowed.ToList(),
            wire => new TelemetryChoices(wire)),
        new WireConverter<AgentVersionPrefs, Dictionary<AgentKind, AgentVersionPref>>(
            prefs => prefs.Entries.ToDictionary(),
            wire => wire.Aggregate(AgentVersionPrefs.None, (prefs, entry) => prefs.With(entry.Key, entry.Value))),
        new WireConverter<VersionChoices, VersionChoicesWire>(
            choices => new VersionChoicesWire(choices.Installs.ToDictionary(), choices.Freezes.ToDictionary()),
            wire => FromWire(wire)),
        new WireConverter<LaunchConfigs, Dictionary<AgentKind, AgentLaunchConfigs>>(
            configs => configs.Agents.ToDictionary(),
            wire => wire.Aggregate(LaunchConfigs.None, (configs, entry) => configs.With(entry.Key, entry.Value))),
        new WireConverter<LaunchMethods, LaunchMethodsWire>(
            methods => new LaunchMethodsWire(methods.DefaultId, methods.Choices.ToList()),
            wire => LaunchMethods.Of(wire.DefaultId, wire.Subscriptions ?? [])),
        new WireConverter<BrowserProfiles, List<SubscriptionBrowser>>(
            profiles => profiles.Entries.ToList(),
            wire => BrowserProfiles.Of(wire)),
        new WireConverter<AgentTokens, List<AgentToken>>(
            tokens => tokens.Items.ToList(),
            wire => new AgentTokens(wire))
    ];

    private static VersionChoices FromWire(VersionChoicesWire wire)
    {
        var choices = VersionChoices.None;
        foreach (var (agent, executable) in wire.Installs ?? []) choices = choices.WithInstall(agent, executable);
        foreach (var (agent, frozen) in wire.Freezes ?? []) choices = choices.WithFreeze(agent, frozen);
        return choices;
    }

    internal sealed record HistoryFoldersWire(IReadOnlyList<string>? Pinned, IReadOnlyList<string>? Hidden);

    /// <summary>The default method's code and the subscriptions' own methods, a list of agent, subscription and code.</summary>
    internal sealed record LaunchMethodsWire(string? DefaultId, IReadOnlyList<LaunchMethodChoice>? Subscriptions);

    internal sealed record VersionChoicesWire(Dictionary<AgentKind, string>? Installs, Dictionary<AgentKind, bool>? Freezes);
}
