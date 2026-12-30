namespace AgentsToolkit.WinUI.Common.Platform;

/// <param name="IsDefault">Shown in bold where the platform can (the default action).</param>
/// <param name="IsEnabled">False shows the entry greyed out; it cannot be chosen.</param>
public sealed record MenuCommand(
    string Text,
    Action Run,
    bool IsDefault = false,
    bool IsChecked = false,
    bool IsEnabled = true) : MenuEntry
{
    /// <summary>
    ///     What the entry stands for, never its translated text (<c>claude</c>, <c>tiles</c>): the app-drawn menu's row
    ///     carries it as <c>menu-item:&lt;id&gt;</c> for the test engine (docs/testing/harness/ui-ids.md). Null where no test
    ///     needs the entry.
    /// </summary>
    public string? Id { get; init; }
}
