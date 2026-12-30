#if AGENTS_TOOLKIT_TEST_ENGINE
import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// The engine's methods (protocol 1).
@MainActor
enum EngineCommands {
    static let names = ["hello", "windows", "query", "queryAll", "tree", "click", "hover", "fill", "toggle", "select",
                        "waitFor", "screenshot", "window.close", "tray.activate", "tray.menu", "tray.invoke", "tray.state", "hotkey.press",
                        "hotkey.record", "picker.answer", "dialog.answer", "pending", "note", "exit"]
    private static let defaultTimeoutMs = 5_000

    static func run(_ method: String, _ p: [String: Any], engine: Engine) async throws -> Any? {
        switch method {
        case "hello": return hello(engine)
        case "windows": return windows()
        case "query": return try EngineFinder.findOne(EngineTarget.from(p)).map(EngineFinder.props)
        case "queryAll": return try EngineFinder.findAll(EngineTarget.from(p)).map(EngineFinder.props)
        case "tree": return EngineFinder.tree(p["window"] as? String)
        case "click": return try click(p, engine)
        case "hover": return try act(p, "hover", ["leave": p["leave"] as? Bool ?? false], engine) { entry in
            try require(entry.actions.hover, entry, "hover")(!(p["leave"] as? Bool ?? false))
        }
        case "fill": return try fill(p, engine)
        case "toggle": return try act(p, "toggle", ["value": p["value"] ?? NSNull()], engine) { entry in
            if let toggle = entry.actions.toggle { toggle(p["value"] as? Bool) } else { try require(entry.actions.click, entry, "toggle")() }
        }
        case "select": return try select(p, engine)
        case "waitFor": return try await waitFor(p)
        case "screenshot": return try screenshot(p, engine)
        case "window.close": return try closeWindow(p)
        default: return try await shell(method, p, engine: engine)
        }
    }

    private static func hello(_ engine: Engine) -> [String: Any] {
        [
            "protocol": Engine.protocolVersion, "pid": ProcessInfo.processInfo.processIdentifier, "os": "MacOS",
            "version": AppBuild.version, "native": engine.native, "artifacts": engine.artifactsDir,
            "journal": engine.journal.filePath, "started": engine.tray != nil, "loaded": engine.tray?.snapshot != nil,
            "windows": EngineFinder.windows().keys.sorted()
        ]
    }

    private static func windows() -> [[String: Any]] {
        EngineFinder.windows().sorted { $0.key < $1.key }.map { name, window in
            // `number`: the window server's number, for a capture of this window alone (screencapture -l).
            var info: [String: Any] = ["name": name, "title": window.title, "page": name, "width": window.frame.width,
                                       "height": window.contentLayoutRect.height, "number": window.windowNumber]
            if name == "settings" {
                let hidden = hiddenHeights(in: window)
                info["hiddenHeight"] = hidden.page
                info["hiddenNavHeight"] = hidden.nav
            }
            return info
        }
    }

    /// How much of the settings' open page and of the tree lies outside the window until it is scrolled: 0 by design
    /// (docs/design.md). The page is the wider of the window's two scroll views.
    private static func hiddenHeights(in window: NSWindow) -> (page: Double, nav: Double) {
        func scrollViews(_ view: NSView) -> [NSScrollView] {
            view.subviews.flatMap { ($0 as? NSScrollView).map { [$0] } ?? scrollViews($0) }
        }
        func hidden(_ view: NSScrollView?) -> Double {
            guard let view, let document = view.documentView else { return 0 }
            return max(0, (document.frame.height - view.contentView.bounds.height).rounded())
        }
        let views = window.contentView.map(scrollViews)?.sorted { $0.frame.width > $1.frame.width } ?? []
        return (hidden(views.first), views.count > 1 ? hidden(views.last) : 0)
    }

    /// What the title bar's close button does: the window may ask first and stay.
    private static func closeWindow(_ p: [String: Any]) throws -> Any? {
        guard let name = p["window"] as? String, let window = EngineFinder.windows()[name] else {
            throw EngineError(code: EngineError.notFound, message: "No open window to close.")
        }
        // On the next turn: the button's own path may run a dialog.
        DispatchQueue.main.async { window.performClose(nil) }
        return nil
    }

    private static func click(_ p: [String: Any], _ engine: Engine) throws -> [String: Any] {
        let button = p["button"] as? String ?? "primary"
        guard ["primary", "secondary"].contains(button) else {
            throw EngineError(code: EngineError.badParams, message: "'button' must be primary or secondary, not '\(button)'.")
        }
        let taps = p["taps"] as? Int ?? 1
        guard (1...2).contains(taps) else { throw EngineError(code: EngineError.badParams, message: "'taps' must be 1 or 2.") }
        return try act(p, "click", ["button": button, "taps": taps], engine) { entry in
            if button == "secondary" {
                try require(entry.actions.secondaryClick, entry, "right-click")()
            } else if taps == 2, let double = entry.actions.doubleClick {
                double()
            } else {
                try require(entry.actions.click, entry, "click")()
            }
        }
    }

    private static func fill(_ p: [String: Any], _ engine: Engine) throws -> [String: Any] {
        guard let text = p["text"] as? String else { throw EngineError(code: EngineError.badParams, message: "'text' is missing.") }
        let submit = p["submit"] as? Bool ?? false
        return try act(p, "fill", ["text": text, "submit": submit], engine) { entry in
            try require(entry.actions.fill, entry, "fill")(text)
            if submit { entry.actions.submit?() }
        }
    }

    private static func select(_ p: [String: Any], _ engine: Engine) throws -> [String: Any] {
        guard let value = p["value"] as? String else { throw EngineError(code: EngineError.badParams, message: "'value' is missing.") }
        let target = try EngineTarget.from(p)
        let entry = try EngineFinder.find(target)
        try ensureActionable(entry, "select")
        guard let select = entry.actions.select else {
            throw EngineError(code: EngineError.notActionable, message: "\(target.description) is not a select.")
        }
        guard entry.actions.options.contains(where: { $0.value == value }) else {
            throw EngineError(code: EngineError.notFound, message: "No option '\(value)' in \(target.description).",
                              data: ["options": entry.actions.options.map { $0.value }])
        }
        let before = EngineFinder.props(entry)
        engine.journal.append(origin: "engine", kind: "action", action: "select", window: entry.window,
                              target: before["path"] as? String, elementType: "Select", args: ["value": value],
                              before: before, after: before)
        engine.journal.append(origin: "engine", kind: "action", action: "click", window: entry.window,
                              target: "select-option:\(value)", elementType: "Option",
                              args: ["button": "primary", "taps": 1, "option": value])
        select(value)
        return (try? EngineFinder.findOne(target)).flatMap { $0 }.map(EngineFinder.props) ?? before
    }

    /// Finds the control, checks it can be acted on, acts, journals the action with the properties before and after.
    private static func act(_ p: [String: Any], _ action: String, _ args: [String: Any], _ engine: Engine,
                            _ perform: (ControlEntry) throws -> Void) throws -> [String: Any]
    {
        let target = try EngineTarget.from(p)
        let entry = try EngineFinder.find(target)
        try ensureActionable(entry, action)
        let before = EngineFinder.props(entry)
        try perform(entry)
        let after = (try? EngineFinder.findOne(target)).flatMap { $0 }.map(EngineFinder.props) ?? before
        engine.journal.append(origin: "engine", kind: "action", action: action, window: entry.window,
                              target: before["path"] as? String, elementType: "Control", args: args, before: before,
                              after: after)
        return after
    }

    private static func ensureActionable(_ entry: ControlEntry, _ action: String) throws {
        let path = entry.path.joined(separator: " > ")
        if !EngineFinder.isShown(entry) {
            throw EngineError(code: EngineError.notActionable, message: "Cannot \(action) \(path): it is hidden.")
        }
        if !entry.enabled {
            throw EngineError(code: EngineError.notActionable, message: "Cannot \(action) \(path): it is disabled.")
        }
    }

    private static func require<T>(_ action: T?, _ entry: ControlEntry, _ name: String) throws -> T {
        guard let action else {
            throw EngineError(code: EngineError.notActionable,
                              message: "\(entry.path.joined(separator: " > ")) cannot be told to \(name).")
        }
        return action
    }

    // MARK: waitFor

    private static func waitFor(_ p: [String: Any]) async throws -> Any? {
        let target = try EngineTarget.from(p)
        let state = p["state"] as? String ?? "attached"
        let states = ["attached", "detached", "visible", "hidden", "enabled", "disabled", "actionable"]
        guard states.contains(state) else {
            throw EngineError(code: EngineError.badParams, message: "'state' must be one of \(states.joined(separator: ", ")).")
        }
        let text = p["text"] as? String
        let contains = p["contains"] as? String
        let match = p["match"] as? [String: Any] ?? [:]
        let timeout = Double(p["timeoutMs"] as? Int ?? defaultTimeoutMs) / 1000
        let deadline = Date().addingTimeInterval(timeout)
        var last: [String: Any]?
        repeat {
            let entry = (try? EngineFinder.findOne(target)) ?? nil
            last = entry.map(EngineFinder.props)
            if reached(state, entry, last) && texts(last, text, contains) && values(last, match) {
                return last.map { $0 as Any } ?? NSNull()
            }
            try await Task.sleep(for: .milliseconds(50))
        } while Date() < deadline
        throw EngineError(code: EngineError.timeout,
                          message: "\(target.description) did not become \(state) within \(Int(timeout * 1000)) ms.",
                          data: ["last": last.map { $0 as Any } ?? NSNull()])
    }

    private static func reached(_ state: String, _ entry: ControlEntry?, _ props: [String: Any]?) -> Bool {
        let visible = props?["visible"] as? Bool ?? false
        let enabled = props?["enabled"] as? Bool ?? false
        switch state {
        case "detached": return entry == nil
        case "visible": return visible
        case "hidden": return entry == nil || !visible
        case "enabled": return entry != nil && enabled
        case "disabled": return entry != nil && !enabled
        case "actionable": return visible && enabled
        default: return entry != nil
        }
    }

    private static func texts(_ props: [String: Any]?, _ text: String?, _ contains: String?) -> Bool {
        if text == nil && contains == nil { return true }
        guard let props else { return false }
        let all = ((props["text"] as? String).map { [$0] } ?? []) + (props["texts"] as? [String] ?? [])
        return (text.map { all.contains($0) } ?? true) && (contains.map { needle in all.contains { $0.contains(needle) } } ?? true)
    }

    private static func values(_ props: [String: Any]?, _ match: [String: Any]) -> Bool {
        guard !match.isEmpty else { return true }
        guard let props else { return false }
        return match.allSatisfy { key, expected in
            guard let actual = resolve(props, key) else { return expected is NSNull }
            return same(expected, actual)
        }
    }

    private static func resolve(_ node: Any, _ path: String) -> Any? {
        guard let map = node as? [String: Any] else { return nil }
        if let value = map[path] { return value }
        guard let dot = path.firstIndex(of: ".") else { return nil }
        return map[String(path[..<dot])].flatMap { resolve($0, String(path[path.index(after: dot)...])) }
    }

    private static func same(_ expected: Any, _ actual: Any) -> Bool {
        switch expected {
        case is NSNull: return actual is NSNull
        case let flag as Bool where CFGetTypeID(expected as CFTypeRef) == CFBooleanGetTypeID(): return (actual as? Bool) == flag
        case let number as NSNumber: return (actual as? NSNumber).map { $0.doubleValue == number.doubleValue } ?? false
        case let text as String: return "\(actual)" == text
        default: return false
        }
    }

    // MARK: Screenshot

    private static func screenshot(_ p: [String: Any], _ engine: Engine) throws -> [String: Any] {
        let name = p["name"] as? String ?? "shot-\(Int(Date().timeIntervalSince1970 * 1000))"
        guard let windowName = p["window"] as? String ?? (try? EngineTarget.from(p))?.window,
              let window = EngineFinder.windows()[windowName], let view = window.contentView
        else { throw EngineError(code: EngineError.notFound, message: "No open window to capture.") }
        let folder = (engine.artifactsDir as NSString).appendingPathComponent("screenshots")
        try FileManager.default.createDirectory(atPath: folder, withIntermediateDirectories: true)
        let path = (folder as NSString).appendingPathComponent(name + ".png")
        guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
            throw EngineError(code: EngineError.wrongState, message: "The window cannot be drawn.")
        }
        view.cacheDisplay(in: view.bounds, to: bitmap)
        try bitmap.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: path))
        return ["path": path]
    }
}
#endif
