using System.Windows.Input;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;
using AgentsTray.Domain.Config;

namespace AgentsTray.UI.Card;

/// <summary>
///     The commands rows bind to. One shared instance, so row items compare equal across refreshes
///     (and are not rebuilt) while their data stays the same.
/// </summary>
public sealed class RowCommands(
    ICommand removeAccount,
    ICommand focus,
    ICommand openFolder,
    ICommand stop,
    ICommand resume,
    ICommand selectAccount,
    ICommand tileMenu,
    ICommand configMenu,
    ICommand togglePin)
{
    public ICommand RemoveAccount { get; } = removeAccount;
    public ICommand Focus { get; } = focus;
    public ICommand OpenFolder { get; } = openFolder;
    public ICommand Stop { get; } = stop;
    public ICommand Resume { get; } = resume;

    /// <summary>Shows a subscription's details under the tiles (its id as the parameter).</summary>
    public ICommand SelectAccount { get; } = selectAccount;

    /// <summary>A right click on a tile: its menu (hide, background, tile settings), its id as the parameter.</summary>
    public ICommand TileMenu { get; } = tileMenu;

    /// <summary>The configuration in a tile's details: the menu to change it, the tile's id as the parameter.</summary>
    public ICommand ConfigMenu { get; } = configMenu;

    /// <summary>Pins a finished session to the top of Recent, or unpins it (its row as the parameter).</summary>
    public ICommand TogglePin { get; } = togglePin;
}

/// <summary>
///     A subscription tile with the texts its buttons need (they follow the language). The selected tile's
///     details show under the tiles; "New agent" starts the selected tile. The default is chosen in the settings.
/// </summary>
public sealed record AccountItem(AccountRow Row, bool IsSelected, RowCommands Commands, Texts T)
{
    /// <summary>Drawn as an icon (<see cref="TileMode.TwoRows" />): smaller rings, no name, the default's dot in the corner.</summary>
    public bool Icon { get; init; }

    /// <summary>The background behind the tile, its icon and its list line (config <c>tiles</c>).</summary>
    public TileColor Tint { get; init; }

    public bool ShowName => !Icon;

    public bool ShowCornerDot => Icon && Row.IsDefault;

    /// <summary>The details' configuration button: the configuration's name, or "no configuration".</summary>
    public string ConfigLabel => Row.HasConfig ? Row.ConfigName : T.NoConfiguration;

    /// <summary>The configuration button's tooltip, with the whole name the button may cut short.</summary>
    public string ConfigTip => $"{T.ConfigurationMenu}: {ConfigLabel}";

    /// <summary>The tile's configuration mark next to its name (a tile, not an icon).</summary>
    public bool ShowConfigMark => !Icon && Row.HasConfig;

    /// <summary>The list's line: the outer and the inner ring's percentages ("41% · 22%"), a dash for a ring without data.</summary>
    public string RingsText => $"{Row.FiveHourRing?.PercentText ?? "—"} · {Row.LongRing?.PercentText ?? "—"}";
}

/// <summary>A row of subscription tiles.</summary>
public sealed record TileRowItem(ValueList<AccountItem> Tiles)
{
    /// <summary>A row of icons: the narrower gap that spreads eight of them across the area.</summary>
    public bool Icons => Tiles.FirstOrDefault()?.Icon == true;
}

/// <summary>A page's dot under the tiles (more than four): the current one in the accent; a click turns to it.</summary>
public sealed record PageDot(int Index, bool IsCurrent, ICommand Go);

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);

public sealed record RecentItem(RecentRow Row, RowCommands Commands, Texts T)
{
    /// <summary>A row of the session history: a click on it resumes the session, so it has no resume button.</summary>
    public bool InHistory { get; init; }

    public bool ShowResumeButton => !InHistory;

    /// <summary>The pin button's tooltip: pin, or unpin a pinned session.</summary>
    public string PinTip => Row.IsPinned ? T.UnpinSession : T.PinSession;
}

/// <summary>
///     A tab of the session search: every folder (<see cref="Folder" /> null) or one project folder; a pinned one
///     shows a pin.
/// </summary>
public sealed record SearchTabItem(
    string? Folder,
    string Label,
    string CountText,
    bool IsSelected,
    bool IsPinned,
    ICommand Select,
    ICommand Menu);

/// <summary>A page number under the history's results (or a gap, "…"); the current one in the accent.</summary>
public sealed record PagerItem(int Page, string Label, bool IsCurrent, bool IsGap, ICommand Go)
{
    public bool IsPage => !IsGap;
}