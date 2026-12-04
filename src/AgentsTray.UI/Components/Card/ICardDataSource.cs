using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.UI.Components.Card.Models;

namespace AgentsTray.UI.Components.Card;

/// <summary>Where the card's data comes from: the live files, or made-up data for screenshots.</summary>
public interface ICardDataSource
{
    /// <summary>Detailed snapshots (card open) also list recent sessions and folders. Runs on a background thread.</summary>
    CardSnapshot Load(bool detailed);

    /// <summary>
    ///     Every finished session of every agent (newest first, without <paramref name="excludeIds" />), for the session
    ///     search. Runs on a background thread.
    /// </summary>
    IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds);

    /// <summary>Drops stale records; runs once at startup on a background thread.</summary>
    void Housekeeping();
}