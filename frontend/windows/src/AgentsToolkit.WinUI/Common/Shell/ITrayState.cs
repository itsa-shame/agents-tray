using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>What the tray app shows, as the test engine reads it (<c>hello</c>'s loaded, <c>tray.state</c>, the journal).</summary>
public interface ITrayState
{
    /// <summary>Whether the first refresh has been applied, so the card and the menus show the machine as it is.</summary>
    bool HasSnapshot { get; }

    /// <summary>What the tray icon shows now (the sessions its badge counts); null before the tray started.</summary>
    TrayIconState? IconState { get; }

    /// <summary>The card showed or hid (<c>card-shown</c>, <c>card-hidden</c>).</summary>
    event EventHandler<string>? WindowEvent;
}
