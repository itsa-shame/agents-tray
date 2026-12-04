namespace AgentsTray.UI.Common.Platform;

/// <param name="IsDefault">Shown in bold where the platform can (the default action).</param>
/// <param name="IsEnabled">False shows the entry greyed out; it cannot be chosen.</param>
public sealed record MenuCommand(
    string Text,
    Action Run,
    bool IsDefault = false,
    bool IsChecked = false,
    bool IsEnabled = true) : MenuEntry;