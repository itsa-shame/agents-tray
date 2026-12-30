using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Subscriptions.Sync;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Abstractions;

/// <summary>
///     What an agent brings to its subscriptions' folders: the items one folder can take from another (a new one's from
///     the master, a sync with the master), and what the tray keeps in each whatever was copied (a status line).
/// </summary>
public interface IAgentSubscriptions
{
    /// <summary>The agent's own folder: the main subscription's.</summary>
    string MainFolder { get; }

    /// <summary>Every item a subscription's folder can take from another's, in the order the forms list them.</summary>
    IReadOnlyList<SyncItem> Items { get; }

    IReadOnlyList<SeedItem> SeedItems { get; }

    /// <summary>
    ///     The same copies without the shared toolkit's kinds (docs/shared-toolkit/PLAN.md, K11): what a sync with the
    ///     master and a new folder take when a side of them is connected to the toolkit.
    /// </summary>
    IAgentSubscriptions BesideToolkit { get; }

    /// <summary>The items <paramref name="source" /> has to copy (one that cannot be read is left out).</summary>
    IReadOnlyList<SeedItem> SeedChoices(string source);

    /// <summary>
    ///     Creates a new subscription's folder with the chosen items <paramref name="source" /> has and the folder lacks,
    ///     then what the app needs there; returns the items copied. Throws <see cref="IOException" /> when a copy fails or
    ///     is too large.
    /// </summary>
    IReadOnlyList<SeedItem> Seed(string source, string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli);

    /// <summary>What a mirror of the chosen items from <paramref name="source" /> would change in <paramref name="target" />.</summary>
    /// <exception cref="IOException">An item cannot be read, or there is too much.</exception>
    IReadOnlyList<SyncChange> Compare(string source, string target, IReadOnlyCollection<SeedItem> items);

    /// <summary>
    ///     Mirrors the chosen items into <paramref name="target" /> (what it replaces or removes copied into
    ///     <paramref name="backupFolder" /> first), then puts the app's own settings back there.
    /// </summary>
    /// <exception cref="IOException">An item cannot be read or written, or there is too much.</exception>
    SyncReport Mirror(string source, string target, IReadOnlyCollection<SeedItem> items, string backupFolder,
        TrayCli cli);
}
