import Foundation
import Observation

/// A folder's own patterns in a sheet (docs/settings-sheets/PLAN.md; the Windows client's PatternsSheetViewModel): the
/// patterns one a line with how they read, git's rules beside them for a repository, Save patterns and its refusal. The
/// patterns are the folder details' own; Cancel drops what was typed, and a saved change closes the sheet.
@MainActor
@Observable
public final class PatternsSheet: SettingsSheet {
    public let details: FolderDetailsModel
    public var onClose: (() -> Void)?
    /// The folder on this computer whose copy the patterns shape.
    private let folder: String
    private var saving = false
    private var saved = false
    private var closed = false

    public init(details: FolderDetailsModel, folder: String) {
        self.details = details
        self.folder = folder
    }

    public var id: String { "patterns" }
    public var title: String { Texts.format(details.texts.patternsSheetTitle, folder) }
    public var steps: [SheetStep] { [] }
    public var canGoBack: Bool { false }
    public var primaryText: String? { details.texts.saveIgnores }
    public var primaryId: String { "folder-save-patterns" }
    public var canPrimary: Bool { !saving && details.ignoresChanged }
    public var closeText: String { details.texts.cancel }
    public var busyText: String? { nil }

    public func back() {}

    public func primary() {
        guard canPrimary else { return }
        Task { await save() }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        if !saved { details.resetIgnores() }
        onClose?()
    }

    func save() async {
        saving = true
        saved = await details.saveIgnores()
        saving = false
        if saved { close() }
    }
}
