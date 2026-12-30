using System.Globalization;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Folders.Helpers;

/// <summary>
///     When a folder mapping last moved something, in words (docs/protocol/types.md, FolderState: <c>syncedAt</c>,
///     <c>syncedFrom</c>, <c>historyMovedAt</c>, <c>historyMovedFrom</c>, <c>exchangedAt</c>): the files' last
///     synchronization and the git history's last exchange, each with its time and the side the changes came from. The
///     table's column and the details use these; the same rules in the clients that show them.
/// </summary>
public static class FolderTimes
{
    private const string None = "—";

    /// <summary>The table's column: "14:03, from the server"; a dash before the first synchronization.</summary>
    public static string SyncedShort(FolderState folder, Texts texts, DateTimeOffset now, TimeZoneInfo zone)
    {
        return folder.SyncedAt is { } at
            ? JoinSource(Clock(at, now, zone), folder.SyncedFrom, texts)
            : None;
    }

    /// <summary>
    ///     The files' line: "14:03 (2m ago), changes came from the server"; before the first synchronization, that nothing
    ///     was synchronized yet.
    /// </summary>
    public static string Files(FolderState folder, Texts texts, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (folder.SyncedAt is not { } at) return texts.FilesNotSyncedYet;

        var when = When(at, texts, now, zone);
        return folder.SyncedFrom is { } source
            ? Texts.Fill(texts.FilesSynced, when, texts.SyncSource(source))
            : when;
    }

    /// <summary>
    ///     The git history's line: "13:40 (25m ago), branches and tags came from this computer; checked 1m ago"; for a
    ///     folder without a repository, that only its files are kept in step.
    /// </summary>
    public static string History(FolderState folder, Texts texts, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (!folder.Repository) return texts.HistoryNotRepository;

        var moved = folder.HistoryMovedAt is { } at
            ? folder.HistoryMovedFrom is { } source
                ? Texts.Fill(texts.HistoryMoved, When(at, texts, now, zone), texts.SyncSource(source))
                : When(at, texts, now, zone)
            : texts.HistoryNothingMoved;
        return folder.ExchangedAt is { } exchanged
            ? $"{moved}; {Texts.Fill(texts.HistoryChecked, Formatting.Duration(now - exchanged, texts.Language))}"
            : moved;
    }

    /// <summary>"14:03 (2m ago)": the time as a clock shows it, and how long ago that is.</summary>
    public static string When(DateTimeOffset at, Texts texts, DateTimeOffset now, TimeZoneInfo zone)
    {
        return Texts.Fill(texts.WhenAgo, Clock(at, now, zone), Formatting.Duration(now - at, texts.Language));
    }

    /// <summary>The time of day in the user's zone; with the date before it when that is another day than today.</summary>
    public static string Clock(DateTimeOffset at, DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(at, zone);
        var today = TimeZoneInfo.ConvertTime(now, zone).Date;
        return local.ToString(local.Date == today ? "HH:mm" : "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private static string JoinSource(string when, FolderSource? source, Texts texts)
    {
        return source is { } side ? $"{when}, {texts.SyncSource(side)}" : when;
    }
}
