import Foundation
import Observation

/// A start of a new configuration in its sheet: "Empty", or one of the agent's presets with the flags it brings.
public struct ConfigStartRow: Sendable, Hashable, Identifiable {
    /// The start as the settings know it: the empty one's marker or a preset's id.
    public let value: String
    public let text: String
    public let isChecked: Bool

    /// `config-start:empty` or `config-start:<preset id>` (docs/testing/harness/ui-ids.md).
    public var id: String { "config-start:" + value.drop { $0 == "\u{1}" } }
}

/// A launch configuration in a sheet (docs/settings-sheets/PLAN.md; the Windows client's ConfigurationSheetViewModel):
/// Start (a new one: empty or one of the agent's presets, then its name; an edited one: its name), Flags, Variables,
/// Check (the command line it adds, its problems, what the tray sets itself). The editors are the settings' own and
/// draft every change as the page did; Cancel takes the draft back to what it was when the sheet opened, Add / Done
/// keeps it (OK / Apply save it). An edited configuration's steps can be visited in any order; a new one's are walked
/// with Back and Next.
@MainActor
@Observable
public final class ConfigurationSheet: SettingsSheet {
    public enum Step: Int, Sendable, CaseIterable {
        case start, flags, variables, check

        var key: String {
            switch self {
            case .start: "Start"
            case .flags: "Flags"
            case .variables: "Variables"
            case .check: "Check"
            }
        }
    }

    /// A new configuration (Add), or one that exists (Done).
    public let isNew: Bool
    public private(set) var step = Step.start
    /// The start picked; nil for an edited configuration.
    public private(set) var start: String?
    public var onClose: (() -> Void)?
    @ObservationIgnored private let texts: () -> Texts
    @ObservationIgnored private let starts: [(value: String, text: String)]
    @ObservationIgnored private let startFrom: (String) -> Void
    @ObservationIgnored private let restore: () -> Void
    @ObservationIgnored private let name: () -> String
    private var kept = false
    private var closed = false

    /// - Parameters:
    ///   - starts: a new one's starts (value: the empty one's marker or a preset's id); empty for an edited one.
    ///   - start: the start picked as the sheet opens; nil for an edited one.
    ///   - startFrom: replaces the drafted new configuration with one from another start.
    ///   - restore: takes the draft back to what it was when the sheet opened.
    ///   - name: the configuration's name as typed.
    public init(texts: @escaping () -> Texts, starts: [(value: String, text: String)], start: String?,
                startFrom: @escaping (String) -> Void, restore: @escaping () -> Void, name: @escaping () -> String)
    {
        isNew = start != nil
        self.texts = texts
        self.starts = starts
        self.start = start
        self.startFrom = startFrom
        self.restore = restore
        self.name = name
    }

    /// A new one's starts: "Empty", then the agent's presets with their flags; the picked one is checked.
    public var startRows: [ConfigStartRow] {
        starts.map { ConfigStartRow(value: $0.value, text: $0.text, isChecked: $0.value == start) }
    }

    public var id: String { "config" }

    public var title: String {
        isNew ? texts().newConfigurationTitle : Texts.format(texts().editConfigurationTitle, name())
    }

    public var steps: [SheetStep] {
        let texts = texts()
        return SheetStep.path([(Step.start.key, isNew ? texts.configStepStart : texts.configStepName),
                               (Step.flags.key, texts.configStepFlags),
                               (Step.variables.key, texts.configStepVariables),
                               (Step.check.key, texts.configStepCheck)],
                              at: step.rawValue, canGo: !isNew)
    }

    public var canGoBack: Bool { step != .start }

    public var primaryText: String? {
        step != .check ? texts().next : isNew ? texts().configAdd : texts().configDone
    }

    public var primaryId: String { step == .check ? "config-done" : "sheet-next" }

    /// A name is needed to go on; Add / Done keeps the configuration even with problems (they show on Check).
    public var canPrimary: Bool {
        step == .check || !name().trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
    }

    public var closeText: String { texts().cancel }
    public var busyText: String? { nil }

    /// A click on a start: the drafted configuration is made again from it.
    public func chooseStart(_ value: String) {
        guard isNew, value != start else { return }
        start = value
        startFrom(value)
    }

    public func back() {
        guard let previous = Step(rawValue: step.rawValue - 1) else { return }
        step = previous
    }

    public func primary() {
        guard canPrimary else { return }
        if let next = Step(rawValue: step.rawValue + 1) {
            step = next
            return
        }
        kept = true
        close()
    }

    public func go(to key: String) {
        guard !isNew, let target = Step.allCases.first(where: { $0.key == key }) else { return }
        step = target
    }

    public func close() {
        guard !closed else { return }
        closed = true
        if !kept { restore() }
        onClose?()
    }
}
