import Foundation
import Observation

/// The import of the agents' own memories as a sheet over the settings (docs/settings-sheets/PLAN.md; the Windows
/// client's MemoryImportSheetViewModel): Find reads the agents' folders as soon as the sheet opens (nothing found ends
/// there), Choose ticks the groups in a list that fills the sheet, Import writes them and says what it did; Back from
/// Import goes to Choose with the new counts. The work is `MemoryImportModel`'s.
@MainActor
@Observable
public final class MemoryImportSheet: SettingsSheet {
    public enum Step: Int, Sendable { case find, choose, importing }

    public let importer: MemoryImportModel
    public private(set) var step = Step.find
    public var onClose: (() -> Void)?
    private var texts: Texts { importer.texts }
    private var closed = false

    public init(importer: MemoryImportModel) {
        self.importer = importer
    }

    public var id: String { "memory-import" }
    public var title: String { texts.memoryImportTitle }

    public var steps: [SheetStep] {
        SheetStep.path([("Find", texts.memoryImportStepFind), ("Choose", texts.memoryImportStepChoose),
                        ("Import", texts.memoryImportStepImport)], at: step.rawValue)
    }

    public var canGoBack: Bool { step == .importing && importer.working == nil }
    public var primaryText: String? { step == .choose ? texts.memoryImportRun : nil }
    public var primaryId: String { "memory-import-run" }
    public var canPrimary: Bool { importer.canImport }

    /// Close once something was imported or nothing was found; Cancel before.
    public var closeText: String {
        (step == .importing && importer.working == nil) || importer.showsNone ? texts.close : texts.cancel
    }

    public var busyText: String? { nil }

    /// The sheet opened: the filter is cleared and the folders are read; groups found go to Choose.
    public func start() async {
        importer.filter = ""
        await importer.find()
        if importer.hasRows, step == .find { step = .choose }
    }

    public func back() {
        if canGoBack { step = .choose }
    }

    public func primary() {
        guard step == .choose, canPrimary else { return }
        step = .importing
        Task { await importer.importTicked() }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }
}
