using Traika.UI.Components.Card.Models;
using Traika.UI.Components.Card.ViewModels;
using Traika.UI.Resources;

namespace Traika.UI.Components.History.ViewModels;

public sealed record RecentItem(RecentRow Row, RowCommands Commands, Texts T)
{
    /// <summary>A row of the session history: a click on it resumes the session, so it has no resume button.</summary>
    public bool InHistory { get; init; }

    public bool ShowResumeButton => !InHistory;

    /// <summary>The pin button's tooltip: pin, or unpin a pinned session.</summary>
    public string PinTip => Row.IsPinned ? T.UnpinSession : T.PinSession;
}