using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Components.Toolkit.ViewModels;

namespace AgentsTray.WinUI.Tests.Components.Toolkit;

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

    private static Task<T> Refused<T>()
    {
        return Task.FromException<T>(new BackendException(BackendErrorCode.Failed, "the toolkit cannot be read"));
    }
}
