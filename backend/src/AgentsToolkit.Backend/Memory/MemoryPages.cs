using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Sessions;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Memory;

/// <summary>
///     The shared memory's browser (docs/memory-browser/PLAN.md) over the running store: each call reads the store, the
///     tray's record of the agents' writes and the sessions' folders anew, so the window shows what is there now.
/// </summary>
/// <param name="servers">The servers with a key of the store: what they wrote carries the key's user.</param>
internal sealed class MemoryPages(
    MemoryHost memory,
    MemoryWriteJournal journal,
    ISessionsService sessions,
    MemoryServersFile servers,
    ILogger<MemoryPages> logger)
{
    public Task<IReadOnlyList<MemoryPageInfo>> PagesAsync(string? query, CancellationToken cancel)
    {
        return WithBrowser(browser => browser.PagesAsync(query, cancel), cancel);
    }

    /// <exception cref="BackendException">The store does not run, or the page is there no more.</exception>
    public async Task<MemoryPageText> PageAsync(StorePath place, CancellationToken cancel)
    {
        return await WithBrowser(browser => browser.PageAsync(place, cancel), cancel).ConfigureAwait(false) ??
               throw new BackendException(BackendErrorCode.Failed, $"The page {place.Path} is not in the memory any more.");
    }

    public Task<IReadOnlyList<MemoryDiffLine>> DiffAsync(StorePath place, string versionId, CancellationToken cancel)
    {
        return WithBrowser(browser => browser.DiffAsync(place, versionId, cancel), cancel);
    }

    /// <summary>The user's edited text over the version it was made from, recorded as the user's.</summary>
    /// <exception cref="BackendException">The store does not run or refused the page.</exception>
    public Task<MemorySaveOutcome> SaveAsync(StorePath place, string versionId, string body, CancellationToken cancel)
    {
        return WithReader(async reader =>
        {
            var keep = await Browser(reader).WritersToKeepAsync(place, cancel).ConfigureAwait(false);
            var written = await new MemoryPageEditor(reader).SaveAsync(place, versionId, body, cancel).ConfigureAwait(false);
            if (written is null) return MemorySaveOutcome.Conflict;

            // The same text makes no new version: the present one stays its writer's.
            if (written != versionId) Record(place, [.. keep, new MemoryWrite(written, null, null, null)]);
            return MemorySaveOutcome.Saved;
        }, cancel);
    }

    /// <summary>The store was emptied: the record of who wrote its versions goes with them.</summary>
    public void Forget()
    {
        journal.Forget();
    }

    /// <exception cref="BackendException">The store does not run, or does not answer.</exception>
    private Task<T> WithBrowser<T>(Func<MemoryBrowser, Task<T>> read, CancellationToken cancel)
    {
        return WithReader(reader => read(Browser(reader)), cancel);
    }

    private MemoryBrowser Browser(MemoryStoreReader reader)
    {
        return new MemoryBrowser(reader, new MemoryWriters(journal.Read(), Owners(), servers.Ids));
    }

    /// <exception cref="BackendException">The store does not run, or does not answer.</exception>
    private Task<T> WithReader<T>(Func<MemoryStoreReader, Task<T>> use, CancellationToken cancel)
    {
        // The journal and the folders are files: off the connection's thread.
        return Task.Run(async () =>
        {
            var info = memory.Info;
            if (info.State != MemoryState.Running || info.Url is not { } url)
                throw new BackendException(BackendErrorCode.Failed,
                    "The shared memory's store does not run: enable shared memory first.");

            try
            {
                using var reader = new MemoryStoreReader(url, info.DataFolder);
                return await use(reader).ConfigureAwait(false);
            }
            catch (MemoryException error)
            {
                throw new BackendException(BackendErrorCode.Failed, error.Message, error);
            }
        }, cancel);
    }

    /// <summary>The page is saved either way: a record that cannot be written costs only its author.</summary>
    private void Record(StorePath place, IReadOnlyList<MemoryWrite> writes)
    {
        try
        {
            journal.Append(writes);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("memory: who wrote {Page} was not recorded: {Message}", place.Path, error.Message);
        }
    }

    /// <summary>The subscription of every session on this computer.</summary>
    private Dictionary<string, string> Owners()
    {
        return sessions.AgentsToRead().SelectMany(agent => sessions.SessionsOf(agent).Owners())
            .DistinctBy(owner => owner.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(owner => owner.Key, owner => owner.Value, StringComparer.OrdinalIgnoreCase);
    }
}
