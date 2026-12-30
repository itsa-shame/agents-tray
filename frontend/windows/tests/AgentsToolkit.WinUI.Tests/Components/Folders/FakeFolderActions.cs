using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;

namespace AgentsToolkit.WinUI.Tests.Components.Folders;

/// <summary>The shell's folder actions for the view models' tests: what was asked is kept, Mutagen's facts are set.</summary>
internal sealed class FakeFolderActions : IFoldersActions
{
    /// <summary>The machines a folder was mapped to, in order.</summary>
    public List<string> Mapped { get; } = [];

    public List<FolderResolution> Resolved { get; } = [];

    public List<IReadOnlyList<string>> Saved { get; } = [];

    /// <summary>What <see cref="MutagenAsync" /> answers; null: the backend refuses.</summary>
    public MutagenInfo? Mutagen { get; set; } = new("0.18.1");

    public Task MapFolderAsync(string machineId)
    {
        Mapped.Add(machineId);
        return Task.CompletedTask;
    }

    public Task UnmapAsync(FolderState folder)
    {
        return Task.CompletedTask;
    }

    public Task<string?> SetIgnoresAsync(FolderState folder, IReadOnlyList<string> ignores)
    {
        Saved.Add(ignores);
        return Task.FromResult<string?>(null);
    }

    public Task ResolveAsync(FolderState folder, FolderResolution resolution)
    {
        Resolved.Add(resolution);
        return Task.CompletedTask;
    }

    public Task ExchangeAsync(FolderState folder)
    {
        return Task.CompletedTask;
    }

    public Task<MutagenInfo> MutagenAsync()
    {
        return Mutagen is { } info
            ? Task.FromResult(info)
            : Task.FromException<MutagenInfo>(new BackendException(BackendErrorCode.Unavailable, "no backend"));
    }

    public void OpenFolder(string? folder)
    {
    }
}
