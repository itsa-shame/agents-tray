using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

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

    /// <summary>What <see cref="MemoryImportPreviewAsync" /> answers; null: the backend refuses.</summary>
    public IReadOnlyList<MemoryImportGroup>? Groups { get; set; } = [];

    /// <summary>What <see cref="ImportMemoryAsync" /> answers; null: the backend refuses.</summary>
    public MemoryImportResult? Imported { get; set; } = new(0, 0, 0);

    public List<IReadOnlyCollection<MemoryImportChoice>> Chosen { get; } = [];

    /// <summary>What <see cref="CleanMemoryAsync" /> answers: null for a no to the question.</summary>
    public Func<MemoryInfo?> Cleaned { get; set; } = () => new MemoryInfo("3.7.5")
    {
        Enabled = true, Installed = true, State = MemoryState.Running, DataBytes = 0
    };

    public int Cleans { get; private set; }

    public int Browsed { get; private set; }

    public void OpenMemoryBrowser()
    {
        Browsed++;
    }

    public Task<MemoryInfo?> CleanMemoryAsync()
    {
        Cleans++;
        return Task.FromResult(Cleaned());
    }

    public Task<IReadOnlyList<MemoryImportGroup>> MemoryImportPreviewAsync()
    {
        return Groups is { } groups
            ? Task.FromResult(groups)
            : Task.FromException<IReadOnlyList<MemoryImportGroup>>(
                new BackendException(BackendErrorCode.Failed, "the folder cannot be read"));
    }

    public Task<MemoryImportResult> ImportMemoryAsync(IReadOnlyCollection<MemoryImportChoice> choices)
    {
        Chosen.Add(choices);
        return Imported is { } result
            ? Task.FromResult(result)
            : Task.FromException<MemoryImportResult>(new BackendException(BackendErrorCode.Failed, "the store is off"));
    }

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
