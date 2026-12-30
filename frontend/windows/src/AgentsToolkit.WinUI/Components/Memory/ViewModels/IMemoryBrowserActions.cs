using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     What the memory browser asks of the shell (AgentActions over the backend's <c>memory.*</c>;
///     docs/memory-browser/PLAN.md). A refusal comes as a <see cref="Protocol.BackendException" />, which the window
///     words itself. UI thread.
/// </summary>
public interface IMemoryBrowserActions
{
    /// <summary>The pages that match the query, every page for an empty one (<c>memory.pages</c>).</summary>
    Task<IReadOnlyList<MemoryPageInfo>> MemoryPagesAsync(string query);

    /// <summary>A page's text and versions (<c>memory.page</c>).</summary>
    Task<MemoryPageText> MemoryPageAsync(MemoryPageInfo page);

    /// <summary>What a version changed (<c>memory.pageDiff</c>).</summary>
    Task<IReadOnlyList<MemoryDiffLine>> MemoryPageDiffAsync(MemoryPageInfo page, string versionId);

    /// <summary>The page's edited text over the version it was made from (<c>memory.savePage</c>).</summary>
    Task<MemorySaveOutcome> SaveMemoryPageAsync(MemoryPageInfo page, string versionId, string body);

    /// <summary>Asks whether an edit that was not saved may be dropped.</summary>
    Task<bool> DropMemoryEditAsync();

    /// <summary>Who wrote it, with the subscription's and the server's names as they are now.</summary>
    string MemoryWriterName(MemoryWriter writer);
}
