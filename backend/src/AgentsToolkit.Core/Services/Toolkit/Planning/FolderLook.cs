using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Planning;

/// <summary>One folder's side of one entry in a pass: what it holds now against its ledger mark.</summary>
public sealed record FolderLook(FolderSnapshot Folder, ToolkitKey Key, LookStatus Status, FolderEntry? Entry, LedgerMark? Mark)
{
    public string FolderId => Folder.FolderId;

    /// <summary>The set's value the folder matched at its last pass; null when it had none or was never synced.</summary>
    public string? Base => Mark?.Base;

    /// <summary>The format of the folder's own texts of this kind; null when its entries have none.</summary>
    public string? Format => Folder.Formats.GetValueOrDefault(Key.Kind);

    /// <summary>The toolkit put the entry there.</summary>
    public bool IsOwn => Entry is not null && Mark?.Hash is not null;

    public static FolderLook Of(FolderSnapshot folder, ToolkitKey key, ToolkitState state)
    {
        var entry = folder.Entries.GetValueOrDefault(key);
        var mark = state.MarkOf(folder.FolderId, key);
        var status = (mark, entry) switch
        {
            (_, null) when folder.ReceivesOnly => LookStatus.Absent,
            _ when folder.ReceivesOnly => LookStatus.Same,
            (_, null) when mark?.Hash is not null => LookStatus.Removed,
            (_, null) => LookStatus.Absent,
            ({ Hash: { } hash }, _) when hash == entry!.NativeHash => LookStatus.Same,
            _ => LookStatus.Edit
        };
        return new FolderLook(folder, key, status, entry, mark);
    }
}
