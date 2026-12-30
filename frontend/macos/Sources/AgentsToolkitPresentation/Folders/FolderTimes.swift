import AgentsToolkitProtocol
import Foundation

/// When a folder mapping last moved something, in words (docs/protocol/types.md, FolderState: `syncedAt`,
/// `syncedFrom`, `historyMovedAt`, `historyMovedFrom`, `exchangedAt`): the files' last synchronization and the git
/// history's last exchange, each with its time and the side the changes came from. The table's column and the details
/// use these (the Windows client's FolderTimes).
public enum FolderTimes {
    private static let none = "—"

    /// The table's column: "14:03, from the server"; a dash before the first synchronization.
    public static func syncedShort(_ folder: FolderState, _ texts: Texts, now: Date, zone: TimeZone = .current) -> String {
        guard let at = folder.syncedAt else { return none }
        let when = clock(at, now: now, zone: zone)
        return folder.syncedFrom.map { "\(when), \(texts.syncSource($0))" } ?? when
    }

    /// The files' line: "14:03 (2m ago), changes came from the server"; before the first synchronization, that
    /// nothing was synchronized yet.
    public static func files(_ folder: FolderState, _ texts: Texts, now: Date, zone: TimeZone = .current) -> String {
        guard let at = folder.syncedAt else { return texts.filesNotSyncedYet }
        let moment = when(at, texts, now: now, zone: zone)
        return folder.syncedFrom.map { Texts.format(texts.filesSynced, moment, texts.syncSource($0)) } ?? moment
    }

    /// The git history's line: "13:40 (25m ago), branches and tags came from this computer; checked 1m ago"; for a
    /// folder without a repository, that only its files are kept in step.
    public static func history(_ folder: FolderState, _ texts: Texts, now: Date, zone: TimeZone = .current) -> String {
        guard folder.repository else { return texts.historyNotRepository }
        var moved = texts.historyNothingMoved
        if let at = folder.historyMovedAt {
            let moment = when(at, texts, now: now, zone: zone)
            moved = folder.historyMovedFrom.map { Texts.format(texts.historyMoved, moment, texts.syncSource($0)) } ?? moment
        }
        guard let exchanged = folder.exchangedAt else { return moved }
        return moved + "; " + Texts.format(texts.historyChecked, Formatting.duration(from: exchanged, to: now, texts))
    }

    /// "14:03 (2m ago)": the time as a clock shows it, and how long ago that is.
    public static func when(_ at: Date, _ texts: Texts, now: Date, zone: TimeZone = .current) -> String {
        Texts.format(texts.whenAgo, clock(at, now: now, zone: zone), Formatting.duration(from: at, to: now, texts))
    }

    /// The time of day in the user's zone; with the date before it when that is another day than today.
    public static func clock(_ at: Date, now: Date, zone: TimeZone = .current) -> String {
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = zone
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.calendar = calendar
        formatter.timeZone = zone
        formatter.dateFormat = calendar.isDate(at, inSameDayAs: now) ? "HH:mm" : "yyyy-MM-dd HH:mm"
        return formatter.string(from: at)
    }
}
