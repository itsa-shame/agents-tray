using System.Collections.Concurrent;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     The shared memory as its browser shows it (docs/memory-browser/PLAN.md): the pages of every project with who added
///     and last changed each, a page's text with its versions, and what a version changed. Everything is read from the
///     store when it is asked for: it is on this computer, and a few hundred pages take a fraction of a second.
/// </summary>
/// <param name="reader">The running store.</param>
/// <param name="writers">Who wrote what.</param>
public sealed class MemoryBrowser(MemoryStoreReader reader, MemoryWriters writers)
{
    /// <summary>How many pages are asked for at once.</summary>
    private const int Parallel = 8;

    /// <summary>The pages that match <paramref name="query" /> (all for an empty one), the last changed first.</summary>
    /// <exception cref="MemoryException">The store does not answer.</exception>
    public async Task<IReadOnlyList<MemoryPageInfo>> PagesAsync(string? query, CancellationToken cancel)
    {
        var terms = MemoryPageSearch.Terms(query);
        var paths = await reader.PathsAsync(cancel).ConfigureAwait(false);
        var found = new ConcurrentBag<MemoryPageInfo>();
        await System.Threading.Tasks.Parallel.ForEachAsync(paths,
            new ParallelOptions { MaxDegreeOfParallelism = Parallel, CancellationToken = cancel },
            async (path, stop) =>
            {
                if (await reader.PageAsync(path, stop).ConfigureAwait(false) is not { } page ||
                    !MemoryPageSearch.Matches(page, terms))
                    return;

                found.Add(await InfoAsync(page, terms, stop).ConfigureAwait(false));
            }).ConfigureAwait(false);
        return found.OrderByDescending(page => page.Changed).ThenBy(page => page.Project, StringComparer.Ordinal)
            .ThenBy(page => page.Path, StringComparer.Ordinal).ToList();
    }

    /// <summary>The page's present text and its versions, newest first; null when it is there no more.</summary>
    /// <exception cref="MemoryException">The store does not answer.</exception>
    public async Task<MemoryPageText?> PageAsync(StorePath place, CancellationToken cancel)
    {
        if (await reader.PageAsync(place, cancel).ConfigureAwait(false) is not { } page) return null;

        var versions = await reader.VersionsAsync(place, cancel).ConfigureAwait(false);
        return new MemoryPageText(page.Body, versions
            .Select(version => new MemoryPageVersion(version.Id, version.Time,
                writers.Of(page, version.Id, version.Author), version.Characters))
            .ToList())
        {
            VersionId = page.VersionId, CanEdit = MemoryPageEditor.MayEdit(page)
        };
    }

    /// <summary>What an edit of the page would make the store forget of its writers (<see cref="MemoryWriters.OfSummary" />).</summary>
    /// <exception cref="MemoryException">The store does not answer.</exception>
    public async Task<IReadOnlyList<MemoryWrite>> WritersToKeepAsync(StorePath place, CancellationToken cancel)
    {
        return await reader.PageAsync(place, cancel).ConfigureAwait(false) is { SessionId: not null } page
            ? writers.OfSummary(page, await reader.VersionsAsync(place, cancel).ConfigureAwait(false))
            : [];
    }

    /// <summary>What a version changed against the one before it; empty for the first one and for equal texts.</summary>
    /// <exception cref="MemoryException">The store does not answer.</exception>
    public async Task<IReadOnlyList<MemoryDiffLine>> DiffAsync(StorePath place, string versionId,
        CancellationToken cancel)
    {
        var versions = await reader.VersionsAsync(place, cancel).ConfigureAwait(false);
        var before = versions.SkipWhile(version => version.Id != versionId).Skip(1).FirstOrDefault();
        return before is null ? [] : await reader.DiffAsync(place, before.Id, versionId, cancel).ConfigureAwait(false);
    }

    private async Task<MemoryPageInfo> InfoAsync(StorePage page, IReadOnlyList<string> terms, CancellationToken cancel)
    {
        var changedBy = writers.Of(page, page.VersionId, page.Author);
        // A page written once has one version: its history is not asked for.
        var versions = page.Created == page.Updated
            ? []
            : await reader.VersionsAsync(page.Place, cancel).ConfigureAwait(false);
        var first = versions.LastOrDefault();
        return new MemoryPageInfo(page.Place.Workspace, page.Place.Project, page.Place.Path, page.Title, page.Kind,
            page.Created, first is null ? changedBy : writers.Of(page, first.Id, first.Author), page.Updated, changedBy)
        {
            Versions = Math.Max(1, versions.Count),
            Snippet = terms.Count == 0 ? null : MemoryPageSearch.Snippet(page.Body, terms)
        };
    }
}
