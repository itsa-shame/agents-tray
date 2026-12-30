using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Card.ViewModels;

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

    /// <summary>A launch from this tile waits for its folder's first copy to a server: how far, 0 to 100; null for none.</summary>
    public double? Progress { get; init; }

    public bool HasProgress => Progress is not null;

    public double ProgressValue => Progress ?? 0;

    /// <summary>A server's tile: its machine's mark in the corner (a tile, not an icon).</summary>
    public bool ShowMachineMark => Row.IsServer;

    /// <summary>A server that cannot be reached: the tile is drawn faint.</summary>
    public double Opacity => Row.IsAvailable ? 1 : 0.45;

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