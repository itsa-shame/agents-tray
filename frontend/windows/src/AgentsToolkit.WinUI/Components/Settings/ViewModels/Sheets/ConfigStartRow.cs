using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;

/// <summary>
///     A start of a new configuration in its sheet: "Empty", or one of the agent's presets with the flags it brings; a
///     click picks it (<see cref="Choose" /> with <see cref="Value" />).
/// </summary>
/// <param name="Value">The start as the settings know it: the empty one's marker or a preset's id.</param>
public sealed record ConfigStartRow(string Value, string Text, bool IsChecked, ICommand Choose)
{
    /// <summary><c>config-start:empty</c> or <c>config-start:&lt;preset id&gt;</c> (docs/testing/harness/ui-ids.md).</summary>
    public string Id => "config-start:" + Value.TrimStart('\u0001');
}
