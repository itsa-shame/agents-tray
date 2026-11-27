using System.Windows.Input;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;

namespace AgentsTray.UI.Card;

/// <summary>
/// The commands rows bind to. One shared instance, so row items compare equal across refreshes
/// (and are not rebuilt) while their data stays the same.
/// </summary>
public sealed class RowCommands(
    ICommand removeAccount, ICommand focus, ICommand openFolder, ICommand stop, ICommand resume, ICommand selectAccount)
{
    public ICommand RemoveAccount { get; } = removeAccount;
    public ICommand Focus { get; } = focus;
    public ICommand OpenFolder { get; } = openFolder;
    public ICommand Stop { get; } = stop;
    public ICommand Resume { get; } = resume;
    /// <summary>Shows a subscription's details under the tiles (its id as the parameter).</summary>
    public ICommand SelectAccount { get; } = selectAccount;
}

/// <summary>
/// A subscription tile with the texts its buttons need (they follow the language). The selected tile's
/// details show under the tiles; "New agent" starts the selected tile. The default is chosen in the settings.
/// </summary>
public sealed record AccountItem(AccountRow Row, bool IsSelected, RowCommands Commands, Texts T)
{
    /// <summary>Drawn as an icon (<see cref="TileMode.TwoRows"/>): smaller rings, no name, the default's dot in the corner.</summary>
    public bool Icon { get; init; }

    public bool ShowName => !Icon;

    public bool ShowCornerDot => Icon && Row.IsDefault;

    /// <summary>The list's line: the outer and the inner ring's percentages ("41% · 22%"), a dash for a ring without data.</summary>
    public string RingsText => $"{Row.FiveHourRing?.PercentText ?? "—"} · {Row.LongRing?.PercentText ?? "—"}";
}

/// <summary>A row of subscription tiles.</summary>
public sealed record TileRowItem(ValueList<AccountItem> Tiles);

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);

public sealed record RecentItem(RecentRow Row, RowCommands Commands, Texts T);

/// <summary>A tab of the session search: every folder (<see cref="Folder"/> null) or one project folder.</summary>
public sealed record SearchTabItem(string? Folder, string Label, string CountText, bool IsSelected, ICommand Select);
