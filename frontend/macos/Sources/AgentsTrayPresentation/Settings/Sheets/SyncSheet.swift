import Foundation
import Observation

/// The sync with the master as a sheet (docs/settings-sheets/PLAN.md; the Windows client's SyncSheetViewModel):
/// Choose ticks the items once the backend's preview came, Review lists what the ticked ones change (or that nothing
/// would), Sync writes them and Done says what it did. The work is the settings' own (SettingsModel+Master); closing
/// the sheet ends the sync as Cancel did on the page.
@MainActor
@Observable
public final class SyncSheet: SettingsSheet {
    public enum Step: Int, Sendable { case choose, review, done }

    public private(set) var step = Step.choose
    public var onClose: (() -> Void)?
    @ObservationIgnored private unowned let model: SettingsModel
    private var closed = false

    public init(model: SettingsModel) {
        self.model = model
    }

    public var id: String { "sync" }
    public var title: String { model.syncTitle }

    public var steps: [SheetStep] {
        let texts = model.texts
        return SheetStep.path([("Choose", texts.sheetStepChoose), ("Review", texts.sheetStepReview),
                               ("Done", texts.sheetStepDone)], at: step.rawValue)
    }

    /// Back from Review, and from Done after a refusal (the sync can be tried again).
    public var canGoBack: Bool { !model.syncBusy && (step == .review || (step == .done && model.syncDone.isEmpty)) }

    public var primaryText: String? {
        switch step {
        case .choose: model.texts.next
        case .review: model.texts.syncApply
        case .done: nil
        }
    }

    public var primaryId: String { step == .review ? "sync-form-apply" : "sheet-next" }

    public var canPrimary: Bool {
        step == .review
            ? model.canApplySync
            : model.syncLoaded && !model.syncBusy && model.syncChoices.contains { $0.chosen }
    }

    public var closeText: String { model.syncCloseText }

    public var busyText: String? {
        guard model.syncBusy else { return nil }
        return step == .done ? model.texts.sheetWorking : model.texts.sheetReading
    }

    public func back() {
        guard canGoBack else { return }
        step = step == .done ? .review : .choose
    }

    public func primary() {
        guard canPrimary else { return }
        if step == .choose {
            step = .review
        } else if step == .review {
            step = .done
            model.applySync()
        }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        model.cancelSync()
        onClose?()
    }
}
