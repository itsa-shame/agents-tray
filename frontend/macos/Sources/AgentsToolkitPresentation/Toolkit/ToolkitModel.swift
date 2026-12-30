import AgentsToolkitProtocol
import Foundation
import Observation

/// A subscription's box on the Toolkit page: connected or not, with what the last pass found of its folder.
public struct ToolkitSubscriptionRow: Sendable, Hashable, Identifiable {
    /// The server it is on; nil for this computer.
    public let machineId: String?
    public let accountId: String
    /// "Work (Codex)", with the server's name for a server's.
    public let text: String
    public let isChecked: Bool
    /// Why the last pass left it out, what it could not write, or that the server follows another computer.
    public let note: String?

    /// `toolkit-subscription:<machine>/<subscription>` (docs/testing/harness/ui-ids.md).
    public var id: String { "toolkit-subscription:\(machineId ?? MachineIds.local)/\(accountId)" }
}

/// Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md; the Windows client's ToolkitViewModel): the switch,
/// what the toolkit holds and when it last checked, every subscription with its own box, and the conflicts that wait.
/// Ticking the switch opens the first merge in its sheet; a box ticked while the toolkit is on opens that
/// subscription's merge; unticking either saves at once. The state follows `toolkit.changed`.
@MainActor
@Observable
public final class ToolkitModel {
    public private(set) var texts: Texts
    /// The toolkit as last read or told; nil before the first answer.
    public private(set) var info: ToolkitInfo?
    /// Why the backend refused, or why the last pass could not run; nil otherwise.
    public internal(set) var error: String?
    public private(set) var subscriptions: [ToolkitSubscriptionRow] = []
    /// Opens a sheet over the settings window (set by the settings).
    public var openSheet: ((any SettingsSheet) -> Void)?
    /// Names a toolkit folder (`local/work` → "Work (Claude)"; set by the settings).
    public var folderName: (String) -> String = { $0 }
    /// The conflicts appeared or went (the settings' tree shows a dot then).
    public var conflictsChanged: (() -> Void)?

    /// The newest changes of the history (ToolkitModel+History.swift).
    public internal(set) var historyRows: [ToolkitHistoryRow] = []
    /// The history was read at least once.
    public internal(set) var historyRead = false

    var busy = false
    var reads = 0
    var accounts: [AccountRow] = []
    /// The newest change the shown history was read at.
    var historyMark: String?
    let actions: any ToolkitActions

    public init(actions: any ToolkitActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
    }

    public var hasInfo: Bool { info != nil }
    public var isEnabled: Bool { info?.enabled == true }
    public var canToggle: Bool { hasInfo && !busy }
    public var countsText: String { info.map { texts.toolkitCountsText($0.counts) } ?? "" }

    public var lastPassText: String {
        guard let info else { return "" }
        if info.busy { return texts.toolkitBusy }
        guard let at = info.lastPass else { return texts.toolkitNever }
        return Self.time.string(from: at)
    }

    public var hasConflicts: Bool { !(info?.conflicts.isEmpty ?? true) }

    /// The open conflicts, a line each.
    public var conflictsText: String {
        (info?.conflicts ?? []).map { texts.toolkitConflict($0, folderName: folderName) }.joined(separator: "\n")
    }

    /// The page shows: the toolkit as the backend has it now; of two reads under way the later one's answer shows.
    public func read() async {
        reads += 1
        let read = reads
        do {
            let next = try await actions.toolkitInfo()
            if read == reads { show(next) }
        } catch {
            if read == reads { self.error = "\(texts.actionError): \(error.localizedDescription)" }
        }
    }

    /// `toolkit.changed`, or an answer.
    public func show(_ next: ToolkitInfo) {
        let had = hasConflicts
        info = next
        error = next.error
        updateSubscriptions()
        if had != hasConflicts { conflictsChanged?() }
        showHistory(of: next)
    }

    /// Every machine's subscriptions with their switches (the settings' rows).
    public func showSubscriptions(_ rows: [AccountRow]) {
        accounts = rows
        updateSubscriptions()
    }

    public func showTexts(_ next: Texts) {
        texts = next
        updateSubscriptions()
        Task { await readHistory() }
    }

    /// The switch: on opens the first merge in its sheet; off saves at once, every folder keeping what it holds.
    public func toggle() async {
        guard canToggle else { return }
        guard isEnabled else { return open(ToolkitMergeSheet(mode: .enable, model: self)) }
        busy = true
        defer { busy = false }
        do {
            reads += 1
            show(try await actions.disableToolkit())
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// Resolve…: the open conflicts in the sheet, with no steps.
    public func openResolve() {
        guard let conflicts = info?.conflicts, !conflicts.isEmpty else { return }
        open(ToolkitMergeSheet(mode: .resolve, model: self, open: conflicts))
    }

    /// A box: ticked while the toolkit is on, the subscription joins in a sheet; anything else saves at once.
    public func toggle(_ row: ToolkitSubscriptionRow) async {
        if !row.isChecked, isEnabled {
            return open(ToolkitMergeSheet(mode: .join, model: self, machineId: row.machineId, accountId: row.accountId,
                                          joiningName: row.text))
        }
        do {
            error = try await actions.setSharedToolkit(machineId: row.machineId, id: row.accountId,
                                                       connected: !row.isChecked, choices: nil)
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    private func open(_ sheet: ToolkitMergeSheet) {
        openSheet?(sheet)
        Task { await sheet.start() }
    }

    /// When a change was recorded, local time: "18.12 10:15".
    static let when: DateFormatter = {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "dd.MM HH:mm"
        return formatter
    }()

    private func updateSubscriptions() {
        let folders = info?.folders ?? []
        let foreign = Set(info?.foreign ?? [])
        subscriptions = accounts.map { account in
            let id = "\(account.machineId ?? MachineIds.local)/\(account.id)"
            let folder = folders.first { $0.folder == id }
            var note: String?
            if let machine = account.machineId, foreign.contains(machine) {
                note = texts.toolkitForeign
            } else if let why = folder?.unread {
                note = Texts.format(texts.toolkitUnread, why)
            } else if let failed = folder?.failed, failed > 0 {
                note = Texts.format(texts.toolkitFailed, failed)
            }
            return ToolkitSubscriptionRow(machineId: account.machineId, accountId: account.id, text: folderName(id),
                                          isChecked: account.sharedToolkit, note: note)
        }
    }

    /// When the last pass ended, local time.
    private static let time: DateFormatter = {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "HH:mm:ss"
        return formatter
    }()
}
