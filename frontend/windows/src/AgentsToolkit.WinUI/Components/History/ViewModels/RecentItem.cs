using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Card.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.History.ViewModels;

public sealed record RecentItem(RecentRow Row, RowCommands Commands, Texts T)
{
    /// <summary>A row of the session history: a click on it resumes the session, so it has no resume button.</summary>
    public bool InHistory { get; init; }

    public bool ShowResumeButton => !InHistory;

    /// <summary>The pin button's tooltip: pin, or unpin a pinned session.</summary>
    public string PinTip => Row.IsPinned ? T.UnpinSession : T.PinSession;
}