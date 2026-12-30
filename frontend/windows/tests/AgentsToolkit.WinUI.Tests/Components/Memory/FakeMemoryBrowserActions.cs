using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Memory.Helpers;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

/// <summary>The shell's calls of the memory browser for its tests: what was asked is kept, the answers are set.</summary>
internal sealed class FakeMemoryBrowserActions(Texts texts) : IMemoryBrowserActions
{
    public List<string> Queries { get; } = [];

    public List<string> Versions { get; } = [];

    /// <summary>What <see cref="MemoryPagesAsync" /> answers for a query; a fault is the backend's refusal.</summary>
    public Func<string, Task<IReadOnlyList<MemoryPageInfo>>> Pages { get; set; } =
        _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>([]);

    public Func<MemoryPageInfo, Task<MemoryPageText>> Text { get; set; } =
        page => Task.FromResult(new MemoryPageText("text of " + page.Path, []));

    public IReadOnlyList<MemoryDiffLine> Diff { get; set; } = [];

    public static BackendException Refusal { get; } = new(BackendErrorCode.Failed, "the store is off");

    public Task<IReadOnlyList<MemoryPageInfo>> MemoryPagesAsync(string query)
    {
        Queries.Add(query);
        return Pages(query);
    }

    public Task<MemoryPageText> MemoryPageAsync(MemoryPageInfo page)
    {
        return Text(page);
    }

    public Task<IReadOnlyList<MemoryDiffLine>> MemoryPageDiffAsync(MemoryPageInfo page, string versionId)
    {
        Versions.Add(versionId);
        return Task.FromResult(Diff);
    }

    /// <summary>What was saved: the version it was made from and the text.</summary>
    public List<(string VersionId, string Body)> Saves { get; } = [];

    public Func<string, MemorySaveOutcome> Outcome { get; set; } = _ => MemorySaveOutcome.Saved;

    /// <summary>The answer to "Drop the changes?".</summary>
    public bool Drops { get; set; }

    public int Asked { get; private set; }

    public Task<MemorySaveOutcome> SaveMemoryPageAsync(MemoryPageInfo page, string versionId, string body)
    {
        Saves.Add((versionId, body));
        return Task.FromResult(Outcome(versionId));
    }

    public Task<bool> DropMemoryEditAsync()
    {
        Asked++;
        return Task.FromResult(Drops);
    }

    public string MemoryWriterName(MemoryWriter writer)
    {
        return MemoryWords.Writer(texts, writer, id => id == "gone" ? null : id.ToUpperInvariant(), id => id + "-box");
    }
}
