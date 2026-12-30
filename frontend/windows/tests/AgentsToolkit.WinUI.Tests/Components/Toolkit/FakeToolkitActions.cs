using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

namespace AgentsToolkit.WinUI.Tests.Components.Toolkit;

/// <summary>The shell's toolkit actions for the view models' tests: what was asked is kept, the answers are set.</summary>
internal sealed class FakeToolkitActions : IToolkitActions
{
    /// <summary>What <see cref="ToolkitInfoAsync" /> answers; null: the backend refuses.</summary>
    public ToolkitInfo? Info { get; set; } = new();

    /// <summary>The previews answered in turn: the first call takes the first; null: the backend refuses.</summary>
    public Queue<ToolkitPreviewInfo?> Previews { get; } = [];

    /// <summary>What <see cref="EnableToolkitAsync" /> answers.</summary>
    public ToolkitMergeResult Merged { get; set; } = new(true, []) { Info = new ToolkitInfo { Enabled = true } };

    /// <summary>What <see cref="SetSharedToolkitAsync" /> answers: the refusal's text, or null.</summary>
    public string? SetError { get; set; }

    /// <summary>Each preview's question: the machine, the subscription joining, the choices sent.</summary>
    public List<(string? Machine, string? Joining, IReadOnlyDictionary<string, string>? Choices)> Previewed { get; } = [];

    public List<IReadOnlyDictionary<string, string>> Enabled { get; } = [];

    public List<IReadOnlyDictionary<string, string>> Resolved { get; } = [];

    public int Disables { get; private set; }

    /// <summary>The history's pages answered in turn; null: the backend refuses; none left: an empty page.</summary>
    public Queue<ToolkitHistoryPageInfo?> Pages { get; } = [];

    /// <summary>Each page's question: the cursor, the limit, the entry.</summary>
    public List<(string? Before, int Limit, string? Key)> HistoryAsked { get; } = [];

    /// <summary>The changes by id; another id is refused.</summary>
    public Dictionary<string, ToolkitChangeInfo> Changes { get; } = [];

    /// <summary>Changes whose answer waits until the test gives it (before <see cref="Changes" />).</summary>
    public Dictionary<string, TaskCompletionSource<ToolkitChangeInfo>> HeldChanges { get; } = [];

    public List<(string Id, string Key)> Restored { get; } = [];

    public List<string> Undone { get; } = [];

    /// <summary>What an undo answers it left as it is.</summary>
    public IReadOnlyList<string> UndoLeft { get; set; } = [];

    public int Clears { get; private set; }

    /// <summary>Each switch saved: the machine, the subscription, connected or not, the choices of a join.</summary>
    public List<(string? Machine, string Id, bool Connected, IReadOnlyDictionary<string, string>? Choices)> Sets { get; } =
        [];

    public Task<ToolkitInfo> ToolkitInfoAsync()
    {
        return Info is { } info ? Task.FromResult(info) : Refused<ToolkitInfo>();
    }

    public Task<ToolkitPreviewInfo> ToolkitPreviewAsync(string? machineId, string? joining,
        IReadOnlyDictionary<string, string>? choices)
    {
        Previewed.Add((machineId, joining, choices));
        return Previews.Dequeue() is { } preview ? Task.FromResult(preview) : Refused<ToolkitPreviewInfo>();
    }

    public Task<ToolkitMergeResult> EnableToolkitAsync(IReadOnlyDictionary<string, string> choices)
    {
        Enabled.Add(choices);
        return Task.FromResult(Merged);
    }

    public Task<ToolkitInfo> DisableToolkitAsync()
    {
        Disables++;
        return Task.FromResult(new ToolkitInfo());
    }

    public Task<ToolkitInfo> ResolveToolkitAsync(IReadOnlyDictionary<string, string> choices)
    {
        Resolved.Add(choices);
        return Task.FromResult(new ToolkitInfo { Enabled = true });
    }

    public Task<string?> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null)
    {
        Sets.Add((machineId, id, connected, choices));
        return Task.FromResult(SetError);
    }

    public Task<ToolkitHistoryPageInfo> ToolkitHistoryAsync(string? before, int limit, string? key = null)
    {
        HistoryAsked.Add((before, limit, key));
        if (!Pages.TryDequeue(out var page)) return Task.FromResult(new ToolkitHistoryPageInfo([]));

        return page is not null ? Task.FromResult(page) : Refused<ToolkitHistoryPageInfo>();
    }

    public Task<ToolkitChangeInfo> ToolkitChangeAsync(string id)
    {
        if (HeldChanges.TryGetValue(id, out var held)) return held.Task;

        return Changes.TryGetValue(id, out var change) ? Task.FromResult(change) : Refused<ToolkitChangeInfo>();
    }

    public Task<ToolkitInfo> RestoreToolkitAsync(string id, string key)
    {
        Restored.Add((id, key));
        return Task.FromResult(new ToolkitInfo { Enabled = true, LastChange = "restored" });
    }

    public Task<ToolkitUndoResult> UndoToolkitAsync(string id)
    {
        Undone.Add(id);
        return Task.FromResult(new ToolkitUndoResult(new ToolkitInfo { Enabled = true }) { Left = UndoLeft });
    }

    public Task<ToolkitInfo> ClearToolkitHistoryAsync()
    {
        Clears++;
        return Task.FromResult(new ToolkitInfo { Enabled = true, LastChange = "cleared" });
    }

    private static Task<T> Refused<T>()
    {
        return Task.FromException<T>(new BackendException(BackendErrorCode.Failed, "the toolkit cannot be read"));
    }
}
