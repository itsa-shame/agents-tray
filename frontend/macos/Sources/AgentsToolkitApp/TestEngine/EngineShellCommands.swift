#if AGENTS_TOOLKIT_TEST_ENGINE
import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// The engine's methods around the windows: the tray icon and its menu, dialogs, the folder picker, notes, exit.
extension EngineCommands {
    static func shell(_ method: String, _ p: [String: Any], engine: Engine) async throws -> Any? {
        switch method {
        case "tray.activate":
            try tray(engine).toggleCard(force: true)
            return nil
        case "tray.menu":
            let tray = try tray(engine)
            engine.lastTrayMenu = nil
            tray.showMenu()
            guard let menu = engine.lastTrayMenu else {
                throw EngineError(code: EngineError.wrongState, message: "The app showed no tray menu.")
            }
            return menuData(menu)
        case "tray.invoke":
            return try trayInvoke(p, engine)
        case "tray.state":
            let state = try tray(engine).iconState
            let look = state.look
            return ["tooltip": state.tooltip.map { $0 as Any } ?? NSNull(), "sessions": look.sessions, "working": look.working,
                    "waiting": look.waiting, "finished": look.finished, "face": look.face.name,
                    "lamp": look.lampName.map { $0 as Any } ?? NSNull(),
                    "badge": look.sessions > 0 ? BadgeGlyphs.label(look.sessions) as Any : NSNull(), "drawn": true]
        case "hotkey.press", "hotkey.record":
            throw EngineError(code: EngineError.wrongState, message: "The macOS client has no global shortcuts.")
        case "picker.answer":
            return ["delivered": answerPicker(p["folder"] as? String ?? p["file"] as? String, engine)]
        case "dialog.answer":
            guard let button = p["button"] as? String else {
                throw EngineError(code: EngineError.badParams, message: "'button' is missing.")
            }
            return ["delivered": answerDialog(button, engine)]
        case "pending":
            return pending(engine)
        case "note":
            return engine.journal.append(origin: "engine", kind: "note", action: p["text"] as? String)
        case "exit":
            engine.journal.append(origin: "engine", kind: "shell", action: "exit")
            AppDelegate.quitSoon()
            return ["delivered": true]
        default:
            throw EngineError(code: -32601, message: "No method \(method).")
        }
    }

    private static func tray(_ engine: Engine) throws -> TrayController {
        guard let tray = engine.tray else { throw EngineError(code: EngineError.wrongState, message: "The app has no tray yet.") }
        return tray
    }

    private static func trayInvoke(_ p: [String: Any], _ engine: Engine) throws -> Any? {
        guard let path = p["path"] as? [String], !path.isEmpty else {
            throw EngineError(code: EngineError.badParams, message: "'path' must list the entries' texts.")
        }
        guard let menu = engine.lastTrayMenu else {
            throw EngineError(code: EngineError.wrongState, message: "No tray menu was shown; call tray.menu.")
        }
        var entries = menu
        for (index, text) in path.enumerated() {
            let last = index == path.count - 1
            guard let found = entries.first(where: { entry in
                switch entry {
                case .command(let command): last && command.text == text
                case .submenu(let title, _): !last && title == text
                case .separator: false
                }
            }) else {
                throw EngineError(code: EngineError.notFound, message: "No entry '\(text)' in the tray menu.")
            }
            switch found {
            case .command(let command):
                guard command.isEnabled else {
                    throw EngineError(code: EngineError.notActionable, message: "The entry '\(text)' is disabled.")
                }
                engine.journal.append(origin: "engine", kind: "menu", action: "chosen", args: ["menu": "tray", "path": path])
                command.run()
            case .submenu(_, let children):
                entries = children
            case .separator:
                break
            }
        }
        return nil
    }

    private static func menuData(_ entries: [MenuEntry]) -> [[String: Any]] {
        entries.map { entry in
            switch entry {
            case .command(let command):
                ["type": "command", "text": command.text, "checked": command.isChecked, "enabled": command.isEnabled]
            case .submenu(let title, let children):
                ["type": "submenu", "text": title, "items": menuData(children)]
            case .separator:
                ["type": "separator"]
            }
        }
    }

    private static func answerDialog(_ button: String, _ engine: Engine) -> Bool {
        engine.journal.append(origin: "engine", kind: "dialog", action: "answered", args: ["button": button])
        guard let pending = engine.pendingQuestion else {
            engine.queuedAnswer = button
            return false
        }
        engine.pendingQuestion = nil
        pending.answer.resume(returning: button)
        return true
    }

    private static func answerPicker(_ folder: String?, _ engine: Engine) -> Bool {
        engine.journal.append(origin: "engine", kind: "picker", action: "answered", args: ["folder": folder ?? NSNull()])
        guard let pending = engine.pendingPicker else {
            engine.queuedFolder = .some(folder)
            return false
        }
        engine.pendingPicker = nil
        pending.answer.resume(returning: folder)
        return true
    }

    private static func pending(_ engine: Engine) -> [String: Any] {
        let dialog: Any = engine.pendingQuestion.map { pending in
            ["dialog": pending.question.kind, "title": pending.question.title, "message": pending.question.message,
             "buttons": pending.question.buttons] as [String: Any]
        } ?? NSNull()
        let picker: Any = engine.pendingPicker.map { ["title": $0.title, "kind": engine.pendingPickerKind] as [String: Any] }
            ?? NSNull()
        return ["dialog": dialog, "picker": picker, "hotkey": NSNull()]
    }
}
#endif
