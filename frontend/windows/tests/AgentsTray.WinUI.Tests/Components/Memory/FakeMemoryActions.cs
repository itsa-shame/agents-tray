using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Components.Memory.ViewModels;

namespace AgentsTray.WinUI.Tests.Components.Memory;

/// <summary>The shell's memory actions for the view model's tests: what was asked is kept, the answers are set.</summary>
internal sealed class FakeMemoryActions : IMemoryActions
{
    /// <summary>What <see cref="MemoryInfoAsync" /> answers; null: the backend refuses.</summary>
    public MemoryInfo? Info { get; set; } = new("3.7.5");

    /// <summary>What <see cref="SetMemoryEnabledAsync" /> answers for a value; null: the backend refuses.</summary>
    public Func<bool, MemoryInfo?> Answer { get; set; } = enabled => new MemoryInfo("3.7.5")
    {
        Enabled = enabled, State = enabled ? MemoryState.Downloading : MemoryState.Off
    };

    public List<bool> Asked { get; } = [];

    public Task<MemoryInfo> MemoryInfoAsync()
    {
        return Info is { } info
            ? Task.FromResult(info)
            : Task.FromException<MemoryInfo>(new BackendException(BackendErrorCode.Failed, "no answer"));
    }

    public Task<MemoryInfo> SetMemoryEnabledAsync(bool enabled)
    {
        Asked.Add(enabled);
        return Answer(enabled) is { } info
            ? Task.FromResult(info)
            : Task.FromException<MemoryInfo>(new BackendException(BackendErrorCode.Storage, "the disk is full"));
    }
}
