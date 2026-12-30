using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>The toolkit's history as the protocol tells it (docs/protocol/types.md, ToolkitHistoryRecordInfo).</summary>
internal static class ToolkitHistoryMap
{
    public static ToolkitHistoryPageInfo Page(HistoryPage page)
    {
        return new ToolkitHistoryPageInfo(page.Records.Select(Record).ToList()) { Next = page.Next };
    }

    public static ToolkitChangeInfo Change(HistoryChangeDetail detail)
    {
        var entries = detail.Entries.Select(entry =>
            new ToolkitEntryChangeInfo(entry.Entry.Key.Kind, entry.Entry.Key.Name, entry.Entry.Change)
            {
                Texts = entry.Texts, CanRestore = entry.CanRestore, InUndo = entry.InUndo
            }).ToList();
        return new ToolkitChangeInfo(Record(detail.Record), entries) { CanUndo = detail.CanUndo };
    }

    public static ToolkitHistoryRecordInfo Record(HistoryRecord record)
    {
        var entries = record.Entries.Select(entry =>
            new ToolkitHistoryEntryInfo(entry.Key.Kind, entry.Key.Name, entry.Change) { Origins = entry.Origins }).ToList();
        var folders = record.Folders.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new ToolkitHistoryFolder(pair.Key, pair.Value.Subscription) { Machine = pair.Value.Machine })
            .ToList();
        return new ToolkitHistoryRecordInfo(record.Id, record.Time, record.Cause, entries) { Folders = folders };
    }
}
