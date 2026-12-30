import AppKit
import SwiftUI

/// A value the test engine reports for a control (`model`, `texts`): JSON's scalars, lists and objects.
indirect enum ControlValue: Sendable, Equatable {
    case string(String)
    case bool(Bool)
    case number(Double)
    case list([ControlValue])
    case null
}

/// What a control can be told to do. A click's or toggle's work runs on the main actor, as the control's own would.
@MainActor
struct ControlActions {
    var click: (@MainActor () -> Void)?
    var secondaryClick: (@MainActor () -> Void)?
    var doubleClick: (@MainActor () -> Void)?
    var hover: (@MainActor (Bool) -> Void)?
    var fill: (@MainActor (String) -> Void)?
    var submit: (@MainActor () -> Void)?
    var toggle: (@MainActor (Bool?) -> Void)?
    /// A select: its options (value, text) and how one is chosen by value.
    var options: [(value: String, text: String)] = []
    var select: (@MainActor (String) -> Void)?

    static let none = ControlActions()
}

/// A control as the engine finds it: its id path in its window, what it shows and what it can do.
@MainActor
struct ControlEntry {
    let key: UUID
    var id: String
    var path: [String]
    var window: String
    /// The window instance the control is in (a window opened again is another one).
    var instance = "card"
    var frame: CGRect = .zero
    var visible = true
    var enabled = true
    var text: String?
    var texts: [String] = []
    var state: [String: ControlValue] = [:]
    var model: [String: ControlValue] = [:]
    var actions = ControlActions.none
}

/// Every identified control on screen, kept only while the test engine runs (`isActive`): the views register their
/// controls through `.control(…)`, the engine looks them up by window and id path. Without the engine a control only
/// carries its accessibility identifier.
@MainActor
final class ControlRegistry {
    static let shared = ControlRegistry()

    private(set) var isActive = false
    private var entries: [UUID: ControlEntry] = [:]
    /// Controls that are not views: the entries of a menu the app showed while the engine drives (`menu-item:<id>`).
    private var virtual: [UUID: ControlEntry] = [:]

    func activate() {
        isActive = true
    }

    func upsert(_ entry: ControlEntry) {
        guard isActive else { return }
        entries[entry.key] = entry
    }

    func update(_ key: UUID, _ change: (inout ControlEntry) -> Void) {
        guard isActive, var entry = entries[key] else { return }
        change(&entry)
        entries[key] = entry
    }

    func remove(_ key: UUID) {
        entries.removeValue(forKey: key)
    }

    /// Forgets a closed window's controls (a window opened again registers its own).
    func removeAll(window: String) {
        entries = entries.filter { $0.value.window != window }
    }

    func setVirtual(_ controls: [ControlEntry]) {
        virtual = Dictionary(uniqueKeysWithValues: controls.map { ($0.key, $0) })
    }

    func clearVirtual() {
        virtual.removeAll()
    }

    /// Every control, those of hidden windows too (the engine decides what counts as shown).
    var all: [ControlEntry] { Array(entries.values) + Array(virtual.values) }
}

/// The window and the id path a control's children are under.
private struct ControlScope: Sendable {
    var window = "card"
    var instance = "card"
    var path: [String] = []
}

private struct ControlScopeKey: EnvironmentKey {
    static let defaultValue = ControlScope()
}

extension EnvironmentValues {
    fileprivate var controlScope: ControlScope {
        get { self[ControlScopeKey.self] }
        set { self[ControlScopeKey.self] = newValue }
    }
}

extension View {
    /// The window the controls inside belong to (`card`, `history`, `settings`), and which one of its kind.
    func controlWindow(_ name: String, instance: String = "card") -> some View {
        environment(\.controlScope, ControlScope(window: name, instance: instance, path: []))
    }

    /// An identified control: its accessibility identifier, and for the test engine its texts, state, model and actions.
    func control(_ id: String, text: String? = nil, texts: [String] = [], enabled: Bool = true,
                 state: [String: ControlValue] = [:], model: [String: ControlValue] = [:],
                 actions: ControlActions = .none) -> some View
    {
        modifier(ControlModifier(id: id, text: text, texts: texts, enabled: enabled, state: state, model: model,
                                 actions: actions))
    }
}

private struct ControlModifier: ViewModifier {
    let id: String
    let text: String?
    let texts: [String]
    let enabled: Bool
    let state: [String: ControlValue]
    let model: [String: ControlValue]
    let actions: ControlActions

    @Environment(\.controlScope) private var scope
    @State private var key = UUID()
    @State private var frame = CGRect.zero

    func body(content: Content) -> some View {
        // The actions are closures over the view's data at this update: they are kept current every time, because the
        // snapshot that registers the control again cannot compare closures (a Resume clicked after the row lost its
        // folder resumed the row as it was before).
        ControlRegistry.shared.update(key) { $0.actions = actions }
        return content
            .accessibilityIdentifier(id)
            .environment(\.controlScope, ControlScope(window: scope.window, instance: scope.instance, path: scope.path + [id]))
            .onGeometryChange(for: CGRect.self) { $0.frame(in: .global) } action: { frame in
                self.frame = frame
                ControlRegistry.shared.update(key) { $0.frame = frame }
            }
            .onAppear { register() }
            .onChange(of: Snapshot(id: id, text: text, texts: texts, enabled: enabled, state: state, model: model,
                                   options: actions.options.flatMap { [$0.value, $0.text] })) {
                register()
            }
            .onDisappear { ControlRegistry.shared.remove(key) }
    }

    private func register() {
        guard ControlRegistry.shared.isActive else { return }
        var entry = ControlEntry(key: key, id: id, path: scope.path + [id], window: scope.window)
        entry.instance = scope.instance
        entry.frame = frame
        entry.text = text
        entry.texts = texts
        entry.enabled = enabled
        entry.state = state
        entry.model = model
        entry.actions = actions
        ControlRegistry.shared.upsert(entry)
    }

    private struct Snapshot: Equatable {
        let id: String
        let text: String?
        let texts: [String]
        let enabled: Bool
        let state: [String: ControlValue]
        let model: [String: ControlValue]
        /// A select's options (value, text, value, text…): new ones register the control again.
        let options: [String]
    }
}

extension ControlValue: ExpressibleByStringLiteral, ExpressibleByBooleanLiteral {
    init(stringLiteral value: String) { self = .string(value) }
    init(booleanLiteral value: Bool) { self = .bool(value) }

    static func of(_ value: String?) -> ControlValue { value.map(ControlValue.string) ?? .null }
    static func of(_ value: Int) -> ControlValue { .number(Double(value)) }
    static func of(_ value: Double) -> ControlValue { .number(value) }
}
