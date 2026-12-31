using Traika.Domain.Sessions;

namespace Traika.UI.Components.Card.Models;

/// <summary>A line of Recent: the session and whether it is pinned.</summary>
public sealed record RecentEntry(RecentSession Session, bool IsPinned);