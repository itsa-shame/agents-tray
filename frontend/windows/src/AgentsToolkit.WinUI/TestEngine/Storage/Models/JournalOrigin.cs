namespace AgentsToolkit.WinUI.TestEngine.Storage.Models;

/// <summary>Who caused a journaled event.</summary>
public enum JournalOrigin
{
    /// <summary>A person's input (a tap, a typed text) caught from the controls' own events.</summary>
    User,

    /// <summary>The engine, on a client's order.</summary>
    Engine,

    /// <summary>The app itself: a window it opened, a menu it showed, a dialog it asked, a launch it requested.</summary>
    App
}
