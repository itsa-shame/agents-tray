using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Domain.Config.Draft;

/// <summary>
///     Settings changed in the settings window and not saved yet, like an IDE's: Apply and OK save them all at
///     once, Cancel and closing the window drop them. Null = unchanged; a value equal to the saved one counts as
///     unchanged (<see cref="Against" />). Subscriptions themselves (add, rename, remove, sign in) are not drafted:
///     they have their own confirmations. <see cref="Tiles" /> holds only the tiles whose look was changed, so a change
///     made meanwhile from the card (hiding a tile) is not undone by saving the draft. A token of
///     <see cref="AgentTokens" /> that is new gets its text when the draft is saved.
/// </summary>
public sealed record SettingsDraft(
    Language? Language = null,
    DefaultChoice? Default = null,
    FolderPin? Folder = null,
    TerminalTarget? Terminal = null,
    Hotkeys? Hotkeys = null,
    ViewChoice? View = null,
    TileLooks? Tiles = null,
    HistoryFolders? History = null,
    VersionChoices? Versions = null,
    LaunchConfigs? Launch = null,
    TerminalAppChoice? TerminalApp = null,
    LaunchMethods? Methods = null,
    StopAction? Stop = null,
    HiddenFolders? Hidden = null,
    TelemetryChoices? Telemetry = null,
    BrowserProfiles? Browsers = null,
    AgentTokens? AgentTokens = null)
{
    public bool IsEmpty => this == None;

    public static readonly SettingsDraft None = new();

    /// <summary>The draft without what equals the saved settings; <paramref name="savedDefault" /> is the default tile's id.</summary>
    public SettingsDraft Against(AppConfig config, string? savedDefault)
    {
        return new SettingsDraft(
            Language == config.Language ? null : Language,
            Default is { } choice && choice.Id == savedDefault ? null : Default,
            Folder is { } pin && pin.Folder == config.PinnedFolder ? null : Folder,
            Terminal == config.Terminal ? null : Terminal,
            Hotkeys == config.Hotkeys ? null : Hotkeys,
            View is { } view && view.Mode == config.SubscriptionView ? null : View,
            Tiles?.Where((id, look) => config.Tiles.For(id) != look) is { IsEmpty: false } tiles ? tiles : null,
            History == config.History ? null : History,
            Versions?.Against(config.Versions),
            Launch == config.LaunchConfigs ? null : Launch,
            TerminalApp is { } app && app.App == config.TerminalApp ? null : TerminalApp,
            Methods == config.LaunchMethods ? null : Methods,
            Stop == config.StopAction ? null : Stop,
            Hidden == config.HiddenFolders ? null : Hidden,
            Telemetry == config.Telemetry ? null : Telemetry,
            Browsers == config.Browsers ? null : Browsers,
            AgentTokens == config.AgentTokens ? null : AgentTokens);
    }

    /// <summary>The config as saving the draft makes it (a Claude default subscription also changes the subscriptions).</summary>
    public AppConfig ApplyTo(AppConfig config)
    {
        return config with
        {
            Language = Language ?? config.Language,
            DefaultAgent = Default?.Agent ?? config.DefaultAgent,
            PinnedFolder = Folder is { } pin ? pin.Folder : config.PinnedFolder,
            Terminal = Terminal ?? config.Terminal,
            Hotkeys = Hotkeys ?? config.Hotkeys,
            SubscriptionView = View is { } view ? view.Mode : config.SubscriptionView,
            Tiles = Tiles is { } tiles ? config.Tiles.Merge(tiles) : config.Tiles,
            History = History ?? config.History,
            Versions = Versions is { } versions ? versions.ApplyTo(config.Versions) : config.Versions,
            LaunchConfigs = Launch ?? config.LaunchConfigs,
            TerminalApp = TerminalApp is { } app ? app.App : config.TerminalApp,
            LaunchMethods = Methods ?? config.LaunchMethods,
            StopAction = Stop ?? config.StopAction,
            HiddenFolders = Hidden ?? config.HiddenFolders,
            Telemetry = Telemetry ?? config.Telemetry,
            Browsers = Browsers ?? config.Browsers,
            AgentTokens = AgentTokens ?? config.AgentTokens
        };
    }

    /// <summary>A tile's look as the settings show it: the drafted one, else the saved one.</summary>
    public TileLook LookOf(AppConfig config, string id)
    {
        return Tiles?.Find(id) ?? config.Tiles.For(id);
    }
}