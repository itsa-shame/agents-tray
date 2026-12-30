using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     The toolkit's folders, entries and answers as they travel between the computer that keeps the toolkit and a
///     server whose folders follow it (docs/protocol/relay.md, Toolkit): an entry as the toolkit's JSON of it.
/// </summary>
public static class ToolkitWire
{
    public static ToolkitSnapshotData Of(FolderSnapshot snapshot)
    {
        return new ToolkitSnapshotData(
            snapshot.Entries.Select(pair => new ToolkitEntryData(pair.Key.ToString(), Json(pair.Value.Item),
                pair.Value.NativeHash, pair.Value.NeutralHash)).ToList(),
            snapshot.Formats.Select(pair => new ToolkitFormatData(pair.Key, pair.Value)).ToList());
    }

    /// <exception cref="FormatException">An entry is not the toolkit's JSON of one.</exception>
    public static FolderSnapshot Of(string folderId, ToolkitSnapshotData data)
    {
        return new FolderSnapshot(folderId,
            data.Entries.ToDictionary(entry => ToolkitKey.Parse(entry.Key),
                entry => new FolderEntry(Item(entry.Item), entry.NativeHash, entry.NeutralHash)),
            data.Formats.ToDictionary(format => format.Kind, format => format.Format));
    }

    public static ToolkitWriteData Of(ToolkitItem item)
    {
        return new ToolkitWriteData(item.Key.ToString(), Json(item.Item), item.Natives, item.NeutralHash);
    }

    /// <exception cref="FormatException">The entry is not the toolkit's JSON of one.</exception>
    public static ToolkitItem Of(ToolkitWriteData data)
    {
        return new ToolkitItem(ToolkitKey.Parse(data.Key), Item(data.Item), data.NeutralHash) { Natives = data.Natives };
    }

    public static ToolkitOutcomeData Of(ApplyOutcome outcome)
    {
        return new ToolkitOutcomeData(outcome.Key.ToString(), (ToolkitApplyResult)outcome.Result)
        {
            NativeHash = outcome.NativeHash, NotHere = outcome.NotHere, Error = outcome.Error
        };
    }

    public static ApplyOutcome Of(ToolkitOutcomeData data)
    {
        return new ApplyOutcome(ToolkitKey.Parse(data.Key), (ApplyResult)data.Result, data.NativeHash)
        {
            NotHere = data.NotHere, Error = data.Error
        };
    }

    public static ToolkitNotesData Of(EntryNotes notes)
    {
        return new ToolkitNotesData(notes.Key.ToString(), notes.NotHere, notes.Notes);
    }

    public static EntryNotes Of(ToolkitNotesData data)
    {
        return new EntryNotes(ToolkitKey.Parse(data.Key), data.NotHere, data.Notes);
    }

    private static string Json(PortableItem item)
    {
        return ItemJson.Write(item).ToJsonString();
    }

    private static PortableItem Item(string json)
    {
        return ItemJson.Read(JsonNode.Parse(json) as JsonObject
                             ?? throw new FormatException("An entry is no JSON object."));
    }
}
