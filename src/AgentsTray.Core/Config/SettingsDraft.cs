using AgentsTray.Core.Agents;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Config;

/// <summary>Where new agents start: always <see cref="Folder"/>, or the last used folder when it is null.</summary>
public sealed record FolderPin(string? Folder);

/// <summary>The default subscription or login: its tile's id and its agent.</summary>
public sealed record DefaultChoice(string Id, AgentKind Agent);

/// <summary>
/// Settings changed in the settings window and not saved yet, like an IDE's: Apply and OK save them all at
/// once, Cancel and closing the window drop them. Null = unchanged; a value equal to the saved one counts as
/// unchanged (<see cref="Against"/>). Subscriptions themselves (add, rename, remove, sign in) are not drafted:
/// they have their own confirmations.
/// </summary>
public sealed record SettingsDraft(
    Language? Language = null,
    DefaultChoice? Default = null,
    FolderPin? Folder = null,
    TerminalTarget? Terminal = null,
    Hotkeys? Hotkeys = null)
{
    public static readonly SettingsDraft None = new();

    public bool IsEmpty => this == None;

    /// <summary>The draft without what equals the saved settings; <paramref name="savedDefault"/> is the default tile's id.</summary>
    public SettingsDraft Against(AppConfig config, string? savedDefault) => new(
        Language == config.Language ? null : Language,
        Default is { } choice && choice.Id == savedDefault ? null : Default,
        Folder is { } pin && pin.Folder == config.PinnedFolder ? null : Folder,
        Terminal == config.Terminal ? null : Terminal,
        Hotkeys == config.Hotkeys ? null : Hotkeys);

    /// <summary>The config as saving the draft makes it (a Claude default subscription also changes accounts.json).</summary>
    public AppConfig ApplyTo(AppConfig config) => config with
    {
        Language = Language ?? config.Language,
        DefaultAgent = Default?.Agent ?? config.DefaultAgent,
        PinnedFolder = Folder is { } pin ? pin.Folder : config.PinnedFolder,
        Terminal = Terminal ?? config.Terminal,
        Hotkeys = Hotkeys ?? config.Hotkeys,
    };
}
