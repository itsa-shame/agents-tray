namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>Which terminal setting the platform has, if any: each is a page of its own in the settings.</summary>
public enum TerminalSetting
{
    /// <summary>macOS: agents always open in Terminal.</summary>
    None,

    /// <summary>Windows: a new Windows Terminal window or a tab of the last one (<see cref="SettingsPageId.Terminal" />).</summary>
    WindowsTerminal,

    /// <summary>Linux: the terminal emulator to start agents in (<see cref="SettingsPageId.TerminalApp" />).</summary>
    Emulator
}
