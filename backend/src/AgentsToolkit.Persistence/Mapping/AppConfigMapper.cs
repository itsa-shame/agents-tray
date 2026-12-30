using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Mapping;

/// <summary>
///     <see cref="AppConfig" /> to and from the repositories. Reading keeps the rules config.json had: a value that is
///     not valid falls back on its own; a last folder that is gone is forgotten, a pinned one is kept (starting there
///     tells the user it is gone); a shortcut an earlier action already has is dropped; an agent the launch
///     configurations do not list gets the defaults' (the presets). Writing changes only what differs from the store;
///     a folder mapping is written only while its machine is.
/// </summary>
public static class AppConfigMapper
{
    /// <summary>More subscription choices of one agent than this are ignored.</summary>
    private const int MaxChoices = 40;

    /// <summary>The settings; null before they were first saved.</summary>
    public static AppConfig? Read(IUnitOfWork work, AppConfig defaults)
    {
        if (work.GeneralSettings.Get() is not { } general) return null;

        var tokens = work.AgentTokens.FindAll();
        return new AppConfig(
            general.Language,
            defaults.Home,
            general.Terminal,
            general.TerminalApp,
            general.DefaultAgent,
            general.PinnedFolder,
            general.LastFolder is { } last && Directory.Exists(last) ? last : null)
        {
            Hotkeys = ReadHotkeys(work.Hotkeys.FindAll()),
            SubscriptionView = general.SubscriptionView,
            StopAction = general.StopAction,
            SharedMemory = general.SharedMemory,
            SharedToolkit = general.SharedToolkit,
            AgentSessions = new AgentSessions(general.AgentsOpenSessions, general.AgentsRunHeadless,
                general.AgentsSendPrompts).Normalized(),
            AgentTokens = new AgentTokens(tokens.Select(token => token.Token)),
            AgentTokenSecrets = tokens.Aggregate(AgentTokenSecrets.None,
                (secrets, token) => secrets.With(token.Token.Id, token.Secret)),
            Tiles = ReadTiles(work.TileLooks.FindAll()),
            History = ReadHistory(work.HistoryFolders.FindAll()),
            HiddenFolders = new HiddenFolders(work.HiddenFolders.FindAll().Select(hidden => hidden.Folder)),
            Telemetry = ReadTelemetry(work),
            PinnedSessions = new PinnedSessions(work.PinnedSessions.FindAll()),
            Versions = work.AgentVersions.FindAll()
                .Aggregate(AgentVersionPrefs.None, (prefs, setting) => prefs.With(setting.Agent, setting.Pref)),
            LaunchConfigs = ReadLaunchConfigs(work, defaults.LaunchConfigs),
            LaunchMethods = LaunchMethods.Of(general.LaunchApp, work.LaunchMethods.FindAll()),
            Browsers = BrowserProfiles.Of(work.BrowserProfiles.FindAll()),
            Machines = new StoredMachines(work.Machines.FindAll()),
            FolderMappings = new FolderMappings(work.FolderMappings.FindAll())
        };
    }

    /// <summary>The telemetry left on (telemetry_allowed); a launch reads it too (LaunchSettingsMapper).</summary>
    public static TelemetryChoices ReadTelemetry(IUnitOfWork work)
    {
        return new TelemetryChoices(work.TelemetryAllowed.FindAll().Select(allowance => allowance.SwitchId));
    }

    /// <summary>Brings the store to <paramref name="config" />; <see cref="IUnitOfWork.Commit" /> saves it.</summary>
    public static void Write(IUnitOfWork work, AppConfig config)
    {
        var general = GeneralSettings.Of(config);
        if (work.GeneralSettings.Get() != general) work.GeneralSettings.Save(general);

        ItemSync.Apply(work.Hotkeys,
            config.Hotkeys.Assigned().Select(assigned => new HotkeyBinding(assigned.Action, assigned.Hotkey)),
            binding => binding.Action);
        ItemSync.Apply(work.TileLooks,
            config.Tiles.Normalized().Entries.Select(entry => AccountTileLook.Of(entry.Key, entry.Value))
                .OfType<AccountTileLook>(),
            look => look.Key);
        ItemSync.Apply(work.HistoryFolders, HistoryOf(config.History), folder => folder.Folder);
        ItemSync.Apply(work.HiddenFolders, config.HiddenFolders.Folders.Select(folder => new HiddenFolder(folder)),
            hidden => hidden.Folder);
        ItemSync.Apply(work.TelemetryAllowed, config.Telemetry.Allowed.Select(id => new TelemetryAllowance(id)),
            allowance => allowance.SwitchId);
        ItemSync.Apply(work.PinnedSessions, config.PinnedSessions.Items, pin => pin.Key);
        ItemSync.Apply(work.AgentVersions,
            config.Versions.Entries.OrderBy(entry => entry.Key)
                .Select(entry => new AgentVersionSetting(entry.Key, entry.Value)),
            setting => setting.Agent);
        WriteLaunchConfigs(work, config.LaunchConfigs);
        ItemSync.Apply(work.LaunchMethods, config.LaunchMethods.Choices, choice => choice.Key);
        ItemSync.Apply(work.BrowserProfiles, config.Browsers.Entries, entry => entry.Key);
        ItemSync.Apply(work.AgentTokens, TokensOf(config), token => token.Token.Id);
        WriteMachines(work, config);
    }

    /// <summary>A token whose text was never made cannot be used: it is not written.</summary>
    private static IEnumerable<StoredAgentToken> TokensOf(AppConfig config)
    {
        return config.AgentTokens.Items
            .Select(token => config.AgentTokenSecrets.Of(token.Id) is { } secret ? new StoredAgentToken(token, secret) : null)
            .OfType<StoredAgentToken>();
    }

    /// <summary>The machines first, so a new mapping has its machine's row in the same commit.</summary>
    private static void WriteMachines(IUnitOfWork work, AppConfig config)
    {
        ItemSync.Apply(work.Machines, config.Machines.Items.Where(machine => machine.Endpoint is not null),
            machine => machine.Id);
        var stored = config.Machines.Items.Where(machine => machine.Endpoint is not null)
            .Select(machine => machine.Id)
            .ToHashSet(StringComparer.Ordinal);
        ItemSync.Apply(work.FolderMappings,
            config.FolderMappings.Items.Where(mapping => stored.Contains(mapping.MachineId)),
            mapping => mapping.Key);
    }

    private static Hotkeys ReadHotkeys(IReadOnlyList<HotkeyBinding> bindings)
    {
        var hotkeys = Hotkeys.None;
        foreach (var action in Hotkeys.Actions)
            if (bindings.FirstOrDefault(binding => binding.Action == action) is { } binding &&
                hotkeys.UsedBy(binding.Hotkey, action) is null)
                hotkeys = hotkeys.With(action, binding.Hotkey);

        return hotkeys;
    }

    /// <summary>A look that is the default is left out, as the config keeps them.</summary>
    private static TileLooks ReadTiles(IReadOnlyList<AccountTileLook> looks)
    {
        return looks.Take(TileLooks.MaxEntries)
            .Where(look => !look.Look.IsDefault)
            .Aggregate(TileLooks.None, (tiles, look) => tiles.With(look.Key, look.Look));
    }

    private static HistoryFolders ReadHistory(IReadOnlyList<HistoryFolder> folders)
    {
        return new HistoryFolders(
            folders.Where(folder => folder.Kind == HistoryFolderKind.Pinned).Select(folder => folder.Folder),
            folders.Where(folder => folder.Kind == HistoryFolderKind.Hidden).Select(folder => folder.Folder));
    }

    /// <summary>The pinned folders in pin order, then the hidden ones.</summary>
    private static IEnumerable<HistoryFolder> HistoryOf(HistoryFolders history)
    {
        return history.Pinned.Select(folder => new HistoryFolder(folder, HistoryFolderKind.Pinned))
            .Concat(history.Hidden.Select(folder => new HistoryFolder(folder, HistoryFolderKind.Hidden)));
    }

    /// <summary>
    ///     The launch configurations alone (the CLI's <c>run --config</c>): each listed agent's configurations in order,
    ///     its default if it has it, its subscriptions' choices; an agent not listed gets <paramref name="defaults" />'.
    /// </summary>
    public static LaunchConfigs ReadLaunchConfigs(IUnitOfWork work, LaunchConfigs defaults)
    {
        var configs = work.LaunchConfigs.FindAll();
        var choices = work.LaunchChoices.FindAll();
        return work.LaunchAgents.FindAll()
            .DistinctBy(agent => agent.Agent)
            .Aggregate(LaunchConfigs.None, (all, agent) =>
            {
                var items = configs.Where(config => config.Agent == agent.Agent)
                    .Select(config => config.Config)
                    .DistinctBy(config => config.Id)
                    .Take(AgentLaunchConfigs.MaxItems)
                    .ToList();
                var agentConfigs = choices.Where(choice => choice.Agent == agent.Agent)
                    .Take(MaxChoices)
                    .Aggregate(new AgentLaunchConfigs(items, null).WithDefault(agent.DefaultId),
                        (current, choice) => current.WithSubscription(choice.AccountId, choice.ConfigId));
                return all.With(agent.Agent, agentConfigs);
            })
            .FillFrom(defaults);
    }

    /// <summary>The agents first, so a new configuration or choice has its agent's row in the same commit.</summary>
    private static void WriteLaunchConfigs(IUnitOfWork work, LaunchConfigs configs)
    {
        var agents = configs.Agents.OrderBy(entry => entry.Key).ToList();
        ItemSync.Apply(work.LaunchAgents,
            agents.Select(entry => new AgentLaunchDefault(entry.Key, entry.Value.DefaultId)),
            agent => agent.Agent);
        ItemSync.Apply(work.LaunchConfigs,
            agents.SelectMany(entry => entry.Value.Items.Select(item => new AgentLaunchConfig(entry.Key, item))),
            config => config.Key);
        ItemSync.Apply(work.LaunchChoices,
            agents.SelectMany(entry => entry.Value.Subscriptions
                .OrderBy(choice => choice.Key, StringComparer.Ordinal)
                .Select(choice => new LaunchConfigChoice(entry.Key, choice.Key, choice.Value))),
            choice => choice.Key);
    }
}
