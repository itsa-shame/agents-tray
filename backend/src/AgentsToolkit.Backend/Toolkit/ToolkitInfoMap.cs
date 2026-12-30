using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Local;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>The toolkit's passes and previews as the protocol tells them (docs/protocol/types.md, Toolkit).</summary>
internal static class ToolkitInfoMap
{
    /// <summary>The toolkit after a pass over <paramref name="folders" /> (their ids).</summary>
    public static ToolkitInfo Of(bool enabled, ToolkitPassResult pass, IReadOnlyList<string> folders, DateTimeOffset at)
    {
        return new ToolkitInfo
        {
            Enabled = enabled,
            Counts = ToolkitKey.Kinds.Select(kind => new ToolkitCount(kind, pass.Counts.GetValueOrDefault(kind))).ToList(),
            Folders = folders.Select(folder => Folder(folder) with
            {
                Unread = pass.Unread.GetValueOrDefault(folder),
                Failed = pass.Outcomes.GetValueOrDefault(folder)?.Count(outcome => outcome.Result == ApplyResult.Failed) ?? 0
            }).ToList(),
            Conflicts = Conflicts(pass.Conflicts),
            LastPass = at
        };
    }

    public static ToolkitPreviewInfo Preview(ToolkitPreview preview)
    {
        var changes = preview.Plan.Actions
            .Where(pair => !pair.Value.IsEmpty)
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new ToolkitFolderChanges(pair.Key, Changes(preview, pair.Key, pair.Value)))
            .ToList();
        return new ToolkitPreviewInfo
        {
            Conflicts = Conflicts(preview.Plan.Conflicts),
            Changes = changes,
            Unread = preview.Unread.Select(pair => Folder(pair.Key) with { Unread = pair.Value }).ToList()
        };
    }

    public static IReadOnlyList<ToolkitConflictInfo> Conflicts(IReadOnlyList<ToolkitConflict> conflicts)
    {
        return conflicts.Select(conflict =>
        {
            var removedIn = conflict.RemovedIn;
            var key = removedIn is null ? conflict.Keys[0] : null;
            return new ToolkitConflictInfo(conflict.Id, conflict.Variants.Select(Variant).ToList())
            {
                Kind = key?.Kind,
                Name = key?.Name,
                RemovedIn = removedIn,
                Keys = removedIn is null ? [] : conflict.Keys.Select(entry => entry.ToString()).ToList()
            };
        }).ToList();
    }

    /// <summary>A folder by its id: <c>local/work</c> is this computer's, <c>&lt;server&gt;/work</c> a server's.</summary>
    public static ToolkitFolderInfo Folder(string folder)
    {
        var slash = folder.IndexOf('/');
        var machine = slash < 0 ? ToolkitFolders.Local : folder[..slash];
        return new ToolkitFolderInfo(folder, machine == ToolkitFolders.Local ? null : machine, folder[(slash + 1)..]);
    }

    private static IReadOnlyList<ToolkitChange> Changes(ToolkitPreview preview, string folder, FolderActions actions)
    {
        var held = preview.Held.GetValueOrDefault(folder) ?? new HashSet<ToolkitKey>();
        var notes = preview.Notes.GetValueOrDefault(folder)?.ToDictionary(note => note.Key) ?? [];
        var writes = actions.Writes.Select(item =>
        {
            var note = notes.GetValueOrDefault(item.Key);
            return new ToolkitChange(item.Key.Kind, item.Key.Name,
                held.Contains(item.Key) ? ToolkitChangeKind.Replaced : ToolkitChangeKind.Added)
            {
                NotHere = note?.NotHere, Notes = note?.Notes ?? []
            };
        });
        var removes = actions.Removes.Select(key => new ToolkitChange(key.Kind, key.Name, ToolkitChangeKind.Removed));
        return writes.Concat(removes).OrderBy(change => change.Kind).ThenBy(change => change.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static ToolkitVariantInfo Variant(ConflictVariant variant)
    {
        return new ToolkitVariantInfo(variant.Id, variant.Folders)
        {
            Kind = variant.Id switch
            {
                ConflictVariant.RemovedId => ToolkitVariantKind.Removed,
                ConflictVariant.RestoreId => ToolkitVariantKind.Restore,
                _ => ToolkitVariantKind.Value
            },
            Text = variant.Item is { } item ? ToolkitTexts.Of(item) : null
        };
    }
}
