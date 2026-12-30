#if AGENTS_TOOLKIT_TEST_ENGINE
import AppKit

/// An engine error: JSON-RPC's own codes and the protocol's (not found, ambiguous, not actionable, timeout, wrong state).
struct EngineError: Error, @unchecked Sendable {
    static let notFound = -32001
    static let ambiguous = -32002
    static let notActionable = -32003
    static let timeout = -32004
    static let wrongState = -32005
    static let badParams = -32602

    let code: Int
    let message: String
    var data: Any?
}

/// A target: `{"window": "settings", "path": ["subscription:work", "rename"]}`, each id looked up under the control the
/// previous one found; an id ending in `*` matches every id with that start.
struct EngineTarget {
    let window: String?
    let path: [String]

    var description: String { (window.map { "\($0):" } ?? "") + path.joined(separator: " > ") }

    static func from(_ params: [String: Any]) throws -> EngineTarget {
        let target = params["target"] ?? params
        if let id = target as? String { return EngineTarget(window: nil, path: [id]) }
        guard let object = target as? [String: Any], let path = object["path"] as? [String], !path.isEmpty else {
            throw EngineError(code: EngineError.badParams, message: "'target' must be an id or {window?, path}.")
        }
        return EngineTarget(window: object["window"] as? String, path: path)
    }
}

/// Finds the registered controls of the open windows and reads their properties as the harness expects them.
@MainActor
enum EngineFinder {
    /// The open windows by the engine's names.
    static var windows: () -> [String: NSWindow] = { [:] }

    static func findAll(_ target: EngineTarget) throws -> [ControlEntry] {
        let open = windows()
        if let window = target.window, open[window] == nil {
            throw EngineError(code: EngineError.notFound,
                              message: "No window '\(window)'; open: \(open.keys.sorted().joined(separator: ", ")).")
        }
        // A window that is not drawn (a locked screen, another Space) may hold back SwiftUI's updates; a layout pass
        // brings its views, and so their controls, up to date.
        for window in open.values { window.contentView?.layoutSubtreeIfNeeded() }
        return ControlRegistry.shared.all
            .filter { entry in
                guard let window = open[entry.window] else { return false }
                return instance(of: window) == entry.instance && (target.window == nil || entry.window == target.window)
            }
            .filter { matches($0.path, target.path) }
    }

    /// Which window of its kind a window is (the card is one for the app's life).
    static func instance(of window: NSWindow) -> String {
        (window as? PanelWindow)?.instance ?? "card"
    }

    static func findOne(_ target: EngineTarget) throws -> ControlEntry? {
        let found = try findAll(target)
        if found.count <= 1 { return found.first }
        let shown = found.filter(isShown)
        if shown.count == 1 { return shown[0] }
        throw EngineError(code: EngineError.ambiguous,
                          message: "\(found.count) controls match \(target.description): "
                              + found.map { $0.path.joined(separator: " > ") }.joined(separator: "; "))
    }

    static func find(_ target: EngineTarget) throws -> ControlEntry {
        guard let entry = try findOne(target) else {
            throw EngineError(code: EngineError.notFound, message: "Nothing matches \(target.description).",
                              data: ["windows": tree(target.window)])
        }
        return entry
    }

    static func isShown(_ entry: ControlEntry) -> Bool {
        guard entry.visible, let window = windows()[entry.window] else { return false }
        return entry.window == "card" || window.isVisible
    }

    /// A control's properties: type, id, path, window, visible, enabled, bounds, text, texts, its state, options,
    /// model.
    static func props(_ entry: ControlEntry) -> [String: Any] {
        var props: [String: Any] = [
            "type": "Control", "id": entry.id, "path": entry.path.joined(separator: " > "), "window": entry.window,
            "visible": isShown(entry), "enabled": entry.enabled,
            "bounds": ["x": (entry.frame.minX * 10).rounded() / 10, "y": (entry.frame.minY * 10).rounded() / 10,
                       "width": entry.frame.width, "height": entry.frame.height]
        ]
        props["text"] = entry.text
        let texts = entry.texts.filter { !$0.isEmpty }
        if !texts.isEmpty { props["texts"] = Array(texts.prefix(12)) }
        for (key, value) in entry.state { props[key] = plain(value) }
        if !entry.actions.options.isEmpty {
            props["options"] = entry.actions.options.map { ["value": $0.value, "text": $0.text] }
        }
        if !entry.model.isEmpty { props["model"] = entry.model.mapValues(plain) }
        return props
    }

    /// The ids of a window's (or every open window's) controls, for an error's data and `tree`.
    static func tree(_ window: String?) -> [String: [String]] {
        var result: [String: [String]] = [:]
        for entry in ControlRegistry.shared.all where window == nil || entry.window == window {
            guard windows()[entry.window] != nil else { continue }
            result[entry.window, default: []].append(entry.path.joined(separator: " > ") + (isShown(entry) ? "" : " (hidden)"))
        }
        return result.mapValues { $0.sorted() }
    }

    static func plain(_ value: ControlValue) -> Any {
        switch value {
        case .string(let text): text
        case .bool(let flag): flag
        case .number(let number): number == number.rounded() && abs(number) < 1e15 ? Int(number) as Any : number
        case .list(let items): items.map(plain)
        case .null: NSNull()
        }
    }

    /// The target's ids in order along the control's path, its last id the control's own.
    private static func matches(_ path: [String], _ target: [String]) -> Bool {
        guard let last = target.last, let own = path.last, idMatches(own, last) else { return false }
        var index = 0
        for id in target.dropLast() {
            while index < path.count - 1 && !idMatches(path[index], id) { index += 1 }
            if index >= path.count - 1 { return false }
            index += 1
        }
        return true
    }

    private static func idMatches(_ id: String, _ pattern: String) -> Bool {
        pattern.hasSuffix("*") ? id.hasPrefix(String(pattern.dropLast())) : id == pattern
    }
}
#endif
