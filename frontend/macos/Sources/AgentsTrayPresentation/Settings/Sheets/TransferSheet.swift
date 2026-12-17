import Foundation
import Observation

/// The copy to another agent as a sheet (docs/settings-sheets/PLAN.md; the Windows client's TransferSheetViewModel):
/// Target picks the subscription written to (the only one is picked already), Choose ticks the kinds, Review lists what
/// they change there with what its agent will not honour, Copy writes them and Done says what it did. The work is the
/// settings' own (SettingsModel+Transfer, TransferFormModel); closing the sheet ends the copy as Cancel did on the page.
@MainActor
@Observable
public final class TransferSheet: SettingsSheet {
    public enum Step: Int, Sendable { case target, choose, review, done }

    public private(set) var step = Step.target
    public var onClose: (() -> Void)?
    @ObservationIgnored private unowned let model: SettingsModel
    private var closed = false

    public init(model: SettingsModel) {
        self.model = model
    }

    public var form: TransferFormModel { model.transfer }

    /// Review or Done: the changes listed, or what the copy did.
    public var isResultStep: Bool { step.rawValue >= Step.review.rawValue }

    public var id: String { "transfer" }
    public var title: String { form.title }

    public var steps: [SheetStep] {
        let texts = model.texts
        return SheetStep.path([("Target", texts.sheetStepTarget), ("Choose", texts.sheetStepChoose),
                               ("Review", texts.sheetStepReview), ("Done", texts.sheetStepDone)], at: step.rawValue)
    }

    /// Back from Choose and Review, and from Done after a refusal (the copy can be tried again).
    public var canGoBack: Bool {
        !form.busy && (step == .choose || step == .review || (step == .done && form.done.isEmpty))
    }

    public var primaryText: String? {
        switch step {
        case .target, .choose: model.texts.next
        case .review: model.texts.transferApply
        case .done: nil
        }
    }

    public var primaryId: String { step == .review ? "transfer-form-apply" : "sheet-next" }

    public var canPrimary: Bool {
        switch step {
        case .target: form.selectedTarget != nil
        case .choose: !form.busy && !form.chosen.isEmpty
        default: form.canApply
        }
    }

    public var closeText: String { form.closeText }

    public var busyText: String? {
        guard form.busy else { return nil }
        return step == .done ? model.texts.sheetWorking : model.texts.sheetReading
    }

    public func back() {
        guard canGoBack else { return }
        step = switch step {
        case .done: .review
        case .review: .choose
        default: .target
        }
    }

    public func primary() {
        guard canPrimary else { return }
        switch step {
        case .target: step = .choose
        case .choose: step = .review
        case .review:
            step = .done
            model.confirmTransfer()
        case .done: break
        }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        model.cancelTransfer()
        onClose?()
    }
}
