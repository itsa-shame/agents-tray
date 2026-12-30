import AgentsToolkitProtocol
import Foundation

/// A recorded change in a list of the history: when, what made it, the entries it touched.
public struct ToolkitHistoryRow: Sendable, Hashable, Identifiable {
    /// The record's id.
    public let recordId: String
    /// "18.12 10:15".
    public let when: String
    /// "Changed in a subscription · from Main (Claude)".
    public let title: String
    /// "skill review — changed"; empty for the toolkit turned off.
    public let entries: String
    public var isSelected = false
    /// `toolkit-change:<id>` in the sheet, `toolkit-history-row:<id>` on the page under it.
    public let id: String

    /// The prefix of a row's id in the history's sheet.
    public static let sheetPrefix = "toolkit-change:"
    /// The prefix of a row's id on the Toolkit page.
    public static let pagePrefix = "toolkit-history-row:"

    @MainActor
    init(texts: Texts, record: ToolkitHistoryRecordInfo, folderName: (String) -> String, prefix: String = sheetPrefix) {
        recordId = record.id
        when = ToolkitModel.when.string(from: record.time)
        title = texts.toolkitRecordTitle(record, folderName: folderName)
        entries = texts.toolkitRecordEntries(record.entries)
        id = prefix + record.id
    }
}

/// The page's History part (docs/toolkit-history/PLAN.md; the Windows client's ToolkitViewModel.History): the newest
/// changes, read again whenever the toolkit names another newest change; a row, or All changes…, opens the history's
/// sheet; Clear history… asks first in a sheet.
extension ToolkitModel {
    /// The changes the page shows.
    public static let historyShown = 5

    public var hasHistory: Bool { !historyRows.isEmpty }
    public var showsHistoryEmpty: Bool { historyRead && historyRows.isEmpty }

    /// The newest changes as the backend answered them (also the screenshots' made-up history).
    public func showHistory(_ page: ToolkitHistoryPageInfo) {
        historyRows = page.records.prefix(Self.historyShown).map {
            ToolkitHistoryRow(texts: texts, record: $0, folderName: folderName, prefix: ToolkitHistoryRow.pagePrefix)
        }
        historyRead = true
    }

    /// The history read again (the page came up, the language changed).
    public func readHistory() async {
        do {
            showHistory(try await actions.toolkitHistory(before: nil, limit: Self.historyShown, key: nil))
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// All changes…, or a row: the history's sheet, opening the row's change.
    public func openHistory(_ initial: String? = nil) {
        let sheet = ToolkitHistorySheet(model: self, initial: initial)
        openSheet?(sheet)
        Task { await sheet.start() }
    }

    /// Clear history…: what it forgets, in a sheet, before it does.
    public func openClear() {
        openSheet?(ToolkitClearSheet(model: self))
    }

    /// The history again when the toolkit names another newest change than the one shown.
    func showHistory(of info: ToolkitInfo) {
        guard !historyRead || info.lastChange != historyMark else { return }
        historyMark = info.lastChange
        Task { await readHistory() }
    }
}
