import Foundation

/// A step in a sheet's path (docs/settings-sheets/PLAN.md): its place and name, the current one strong, those behind
/// ticked; a sheet whose steps can be visited in any order lets each be clicked.
public struct SheetStep: Sendable, Equatable, Identifiable {
    public let key: String
    public let position: Int
    public let name: String
    public let isCurrent: Bool
    public let isDone: Bool
    /// A click goes to the step (an edited configuration's steps); else Back and Next walk the path.
    public let canGo: Bool

    /// The control id: `sheet-step:Choose` (docs/testing/harness/ui-ids.md).
    public var id: String { "sheet-step:\(key)" }
    public var isAhead: Bool { !isCurrent && !isDone }

    /// The path for steps given in order, the one at `at` current, those before it done.
    public static func path(_ steps: [(key: String, name: String)], at: Int, canGo: Bool = false) -> [SheetStep] {
        steps.enumerated().map { index, step in
            SheetStep(key: step.key, position: index + 1, name: step.name, isCurrent: index == at, isDone: index < at,
                      canGo: canGo)
        }
    }
}

/// A sheet over the settings window (docs/settings-sheets/PLAN.md, decision 1; the Windows client's SheetViewModel):
/// a title, the path of its steps, the step's page (a view of its own) and the buttons: Back on the left, the step's
/// action and Cancel / Close on the right. Esc and Cancel close it the same way: the sheet takes back what it drafted,
/// then the settings drop it (`onClose`).
@MainActor
public protocol SettingsSheet: AnyObject {
    /// The sheet's name in ids: the card is `<id>-sheet`.
    var id: String { get }
    var title: String { get }
    /// The path across the top; empty for a sheet of one page.
    var steps: [SheetStep] { get }
    var canGoBack: Bool { get }
    /// The step's action ("Next", "Import", "Sync"); nil hides the button.
    var primaryText: String? { get }
    /// The action's id: `sheet-next`, or the id of the page button it replaces (decision 3).
    var primaryId: String { get }
    var canPrimary: Bool { get }
    /// Cancel before the sheet did anything, Close after.
    var closeText: String { get }
    /// What is on its way, in words; nil at rest.
    var busyText: String? { get }
    /// Set by the settings: drops the sheet once it closed.
    var onClose: (() -> Void)? { get set }
    func back()
    func primary()
    /// A click on a step that `canGo`.
    func go(to key: String)
    /// Cancel, Close or Esc: the sheet's own clean-up, then `onClose`. Only the first call counts.
    func close()
}

extension SettingsSheet {
    public var cardId: String { "\(id)-sheet" }
    public var hasSteps: Bool { !steps.isEmpty }
    public var showsPrimary: Bool { primaryText != nil }
}
