import Foundation
import Observation

/// A server's update in a sheet (docs/settings-sheets/PLAN.md; the Windows client's UpdateSheetViewModel): why it needs
/// one, Update, then the run's steps and what it did. The run is the Machines page's own (`MachinesPageModel.updateRun`),
/// so closing the sheet leaves it running and opening it again shows it; a failed update can run again.
@MainActor
@Observable
public final class UpdateSheet: SettingsSheet {
    public let page: MachinesPageModel
    public var onClose: (() -> Void)?
    private let machineName: String
    private var closed = false

    public init(page: MachinesPageModel) {
        self.page = page
        machineName = page.selected.name
    }

    public var id: String { "update" }
    public var title: String { Texts.format(page.texts.updateSheetTitle, machineName) }
    public var steps: [SheetStep] { [] }
    public var canGoBack: Bool { false }

    /// Update until it runs; again after a failure, not after a success.
    public var primaryText: String? {
        page.updateRun.isRunning || page.hasUpdateDone ? nil : page.texts.updateMachine
    }

    public var primaryId: String { "machine-update-run" }
    public var canPrimary: Bool { page.canUpdate }
    public var closeText: String { page.showsUpdate ? page.texts.close : page.texts.cancel }
    public var busyText: String? { nil }

    public func back() {}

    public func primary() {
        guard canPrimary else { return }
        Task { await page.update() }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }
}
