using AgentsToolkit.Domain.Config;
using AgentsToolkit.UI.Components.Card.Models;
using AgentsToolkit.UI.Resources;

namespace AgentsToolkit.UI.Components.Card.ViewModels;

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