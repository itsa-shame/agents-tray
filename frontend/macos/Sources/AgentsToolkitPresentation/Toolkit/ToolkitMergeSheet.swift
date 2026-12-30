import AgentsToolkitProtocol
import Foundation
import Observation

/// One answer of a conflict in the sheet: its radio button and the value it keeps, to read.
public struct ToolkitVariantRow: Sendable, Hashable, Identifiable {
    public let conflictId: String
    public let variantId: String
    public let label: String
    /// The value's text; nil for a removal or a restore.
    public let body: String?

    /// `toolkit-variant:<conflict>:<variant>`.
    public var id: String { "toolkit-variant:\(conflictId):\(variantId)" }
}

/// A conflict in the sheet: what it is about, its variants, and the one chosen.
public struct ToolkitConflictRow: Sendable, Hashable, Identifiable {
    public let conflictId: String
    /// "skill review", or "Main (Claude) lost 7 entries at once".
    public let title: String
    public let variants: [ToolkitVariantRow]
    public var chosen: String?

    /// `toolkit-conflict:<id>`.
    public var id: String { "toolkit-conflict:\(conflictId)" }
    /// The chosen variant's text; empty before a choice and for a removal.
    public var chosenText: String { variants.first { $0.variantId == chosen }?.body ?? "" }
}

/// The toolkit's sheet (docs/shared-toolkit/PLAN.md, U2, K9; the Windows client's ToolkitMergeSheetViewModel):
/// Conflicts (a variant per conflict, the chosen one's text to read), then Changes (what each folder gets), then the
/// action: turn the toolkit on, connect a subscription, or, for the open conflicts alone and with no steps, apply the
/// choices. The changes are previewed with the choices made; when the folders changed meanwhile, the sheet comes back
/// to Conflicts with what is open now.
@MainActor
@Observable
public final class ToolkitMergeSheet: SettingsSheet {
    public enum Mode: Sendable { case enable, join, resolve }

    public let mode: Mode
    public private(set) var conflicts: [ToolkitConflictRow] = []
    public private(set) var changesText = ""
    public private(set) var isChangesStep = false
    public private(set) var error: String?
    public var onClose: (() -> Void)?
    /// The subscription joining (`.join`).
    let machineId: String?
    let accountId: String?
    let joiningName: String
    private let model: ToolkitModel
    private var loaded = false
    private var working: String?
    private var closed = false
    private var texts: Texts { model.texts }

    init(mode: Mode, model: ToolkitModel, machineId: String? = nil, accountId: String? = nil, joiningName: String = "",
         open: [ToolkitConflictInfo]? = nil) {
        self.mode = mode
        self.model = model
        self.machineId = machineId
        self.accountId = accountId
        self.joiningName = joiningName
        if let open {
            showConflicts(open)
            loaded = true
        }
    }

    public var id: String { "toolkit-merge" }

    public var title: String {
        switch mode {
        case .enable: texts.toolkitEnableTitle
        case .join: Texts.format(texts.toolkitJoinTitle, joiningName)
        case .resolve: texts.toolkitResolveTitle
        }
    }

    public var steps: [SheetStep] {
        mode == .resolve ? [] : SheetStep.path([("Conflicts", texts.toolkitStepConflicts),
                                                ("Changes", texts.toolkitStepChanges)], at: isChangesStep ? 1 : 0)
    }

    public var canGoBack: Bool { isChangesStep && working == nil }

    public var primaryText: String? {
        if !isChangesStep, mode != .resolve { return texts.next }
        return switch mode {
        case .enable: texts.toolkitEnableButton
        case .join: texts.toolkitConnectButton
        case .resolve: texts.toolkitApplyButton
        }
    }

    public var primaryId: String { "sheet-next" }
    public var canPrimary: Bool { working == nil && loaded && conflicts.allSatisfy { $0.chosen != nil } }
    public var closeText: String { texts.cancel }
    public var busyText: String? { working }
    public var isConflictsStep: Bool { !isChangesStep }
    public var hasConflicts: Bool { !conflicts.isEmpty }
    /// The preview came and nothing differs.
    public var showsNoConflicts: Bool { loaded && conflicts.isEmpty && !isChangesStep }
    public var showsNoChanges: Bool { isChangesStep && changesText.isEmpty && working == nil }

    /// The sheet is shown: the merge's conflicts are read (a resolve is given the open ones).
    func start() async {
        if mode != .resolve { await preview(changes: false) }
    }

    public func choose(_ conflictId: String, _ variantId: String) {
        guard let index = conflicts.firstIndex(where: { $0.conflictId == conflictId }) else { return }
        conflicts[index].chosen = variantId
    }

    public func back() {
        if canGoBack { isChangesStep = false }
    }

    public func primary() {
        guard canPrimary else { return }
        if !isChangesStep, mode != .resolve {
            Task { await preview(changes: true) }
        } else {
            Task { await apply() }
        }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }

    private var choices: [String: String] {
        Dictionary(conflicts.compactMap { row in row.chosen.map { (row.conflictId, $0) } }) { first, _ in first }
    }

    /// The merge previewed: its conflicts first, then (`changes`) with the choices made.
    private func preview(changes: Bool) async {
        working = texts.toolkitReading
        defer { working = nil }
        do {
            let next = try await model.actions.toolkitPreview(machineId: machineId, joining: accountId,
                                                              choices: changes ? choices : nil)
            if !changes || !next.conflicts.isEmpty {
                if changes { error = texts.toolkitConflictsChanged }
                showConflicts(next.conflicts)
                isChangesStep = false
            } else {
                changesText = next.changes.flatMap { texts.toolkitChangeLines($0, folderName: model.folderName) }
                    .joined(separator: "\n")
                isChangesStep = true
            }
            loaded = true
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    private func apply() async {
        working = texts.toolkitWriting
        defer { working = nil }
        do {
            switch mode {
            case .enable:
                let merged = try await model.actions.enableToolkit(choices: choices)
                guard merged.done else {
                    error = texts.toolkitConflictsChanged
                    showConflicts(merged.conflicts)
                    isChangesStep = false
                    return
                }
                if let info = merged.info { model.show(info) }
            case .join:
                if let refused = try await model.actions.setSharedToolkit(machineId: machineId, id: accountId ?? "",
                                                                         connected: true, choices: choices) {
                    error = refused
                    return
                }
            case .resolve:
                model.show(try await model.actions.resolveToolkit(choices: choices))
            }
            close()
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    private func showConflicts(_ next: [ToolkitConflictInfo]) {
        let name = model.folderName
        conflicts = next.map { conflict in
            ToolkitConflictRow(conflictId: conflict.id, title: texts.toolkitConflict(conflict, folderName: name),
                               variants: conflict.variants.map { variant in
                                   ToolkitVariantRow(conflictId: conflict.id, variantId: variant.id,
                                                     label: texts.toolkitVariant(conflict, variant, folderName: name),
                                                     body: variant.text)
                               },
                               chosen: nil)
        }
    }
}
