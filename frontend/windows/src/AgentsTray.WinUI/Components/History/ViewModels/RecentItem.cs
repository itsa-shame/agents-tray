using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Card.ViewModels;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.History.ViewModels;

public sealed record RecentItem(RecentRow Row, RowCommands Commands, Texts T)
{
    /// <summary>A row of the session history: a click on it resumes the session, so it has no resume button.</summary>
    public bool InHistory { get; init; }

    public bool ShowResumeButton => !InHistory;

    /// <summary>The pin button's tooltip: pin, or unpin a pinned session.</summary>
    public string PinTip => Row.IsPinned ? T.UnpinSession : T.PinSession;
}