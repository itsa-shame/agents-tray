#if AGENTS_TOOLKIT_TEST_ENGINE
import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// The end-to-end harness's engine (docs/testing/harness/README.md, Engine protocol 1), started with
/// `--ui-test-control <folder> [--ui-test-artifacts-dir <folder>] [--ui-test-native]`: JSON-RPC over a Unix socket whose
/// address it writes to `<control>/engine.json`; controls found through `.control(…)`; the tray menu, the app's menus,
/// dialogs and the folder picker handed to the client instead of shown (unless native).
@MainActor
final class Engine: DialogAnswering {
    static let protocolVersion = 1
    private(set) static var current: Engine?

    let controlDir: String
    let artifactsDir: String
    let native: Bool
    let journal: EngineJournal
    var tray: TrayController?
    var lastTrayMenu: [MenuEntry]?
    var pendingQuestion: (question: Dialogs.Question, answer: CheckedContinuation<String, Never>)?
    var pendingPicker: (title: String, answer: CheckedContinuation<String?, Never>)?
    /// What the pending picker picks: `folder` or `file`.
    var pendingPickerKind = "folder"
    var queuedAnswer: String?
    var queuedFolder: (String?)?
    private var listener: UnixListener?

    private init(controlDir: String, artifactsDir: String, native: Bool) {
        self.controlDir = controlDir
        self.artifactsDir = artifactsDir
        self.native = native
        journal = EngineJournal(artifactsDir: artifactsDir)
    }

    /// Starts the engine when the switches ask for it.
    static func startIfAsked(_ arguments: [String] = CommandLine.arguments) {
        guard let index = arguments.firstIndex(of: "--ui-test-control"), index + 1 < arguments.count else { return }
        let control = arguments[index + 1]
        let artifacts = arguments.firstIndex(of: "--ui-test-artifacts-dir")
            .flatMap { $0 + 1 < arguments.count ? arguments[$0 + 1] : nil } ?? (control as NSString).appendingPathComponent("artifacts")
        let engine = Engine(controlDir: control, artifactsDir: artifacts, native: arguments.contains("--ui-test-native"))
        current = engine
        engine.start()
    }

    func attach(_ tray: TrayController) {
        self.tray = tray
        EngineFinder.windows = { [weak tray] in
            var open = tray?.windows.open ?? [:]
            // The card is one window for the app's life, listed shown or hidden: its controls stay reachable after it hides
            // (as the other clients' engines have it), a control counting as shown by its own view.
            if let panel = tray?.panel { open["card"] = panel }
            return open
        }
        guard !native else { return }
        tray.engineMenu = { [weak self] entries in self?.lastTrayMenu = entries }
    }

    private func start() {
        ControlRegistry.shared.activate()
        if !native {
            Dialogs.shared.engine = self
            MenuPresenter.shared.handToEngine = { [weak self] window, entries in self?.offerMenu(window, entries) }
        }
        let address = (controlDir as NSString).appendingPathComponent("engine.sock")
        do {
            let listener = try UnixListener(path: address)
            self.listener = listener
            listener.start { [weak self] line, connection, reply in
                Task { @MainActor in await self?.handle(line, connection: connection, reply: reply) }
            }
            try announce(address)
            journal.append(origin: "app", kind: "shell", action: "engine-started")
        } catch {
            ClientLog.shared.error("test engine: \(error.localizedDescription)")
        }
    }

    private func announce(_ address: String) throws {
        let announcement: [String: Any] = ["protocol": Self.protocolVersion, "pid": ProcessInfo.processInfo.processIdentifier,
                                           "address": address, "methods": EngineCommands.names.sorted()]
        let data = try JSONSerialization.data(withJSONObject: announcement, options: [.sortedKeys])
        let file = (controlDir as NSString).appendingPathComponent("engine.json")
        let temporary = file + ".tmp"
        try data.write(to: URL(fileURLWithPath: temporary))
        _ = rename(temporary, file)
    }

    private func handle(_ line: String, connection: UUID, reply: @escaping @Sendable (String) -> Void) async {
        guard let data = line.data(using: .utf8),
              let message = (try? JSONSerialization.jsonObject(with: data)) as? [String: Any],
              let method = message["method"] as? String
        else { return }
        let id = message["id"]
        let params = message["params"] as? [String: Any] ?? [:]
        journal.subscribe(connection) { reply($0) }
        let response: [String: Any]
        do {
            let result = try await EngineCommands.run(method, params, engine: self)
            response = ["jsonrpc": "2.0", "id": id ?? NSNull(), "result": result ?? NSNull()]
        } catch let error as EngineError {
            var body: [String: Any] = ["code": error.code, "message": error.message]
            if let data = error.data { body["data"] = data }
            response = ["jsonrpc": "2.0", "id": id ?? NSNull(), "error": body]
        } catch {
            response = ["jsonrpc": "2.0", "id": id ?? NSNull(),
                        "error": ["code": -32603, "message": "\(method) failed: \(error.localizedDescription)"]]
        }
        guard id != nil, let json = try? JSONSerialization.data(withJSONObject: response),
              let text = String(data: json, encoding: .utf8)
        else { return }
        reply(text)
    }

    // MARK: Dialogs and the picker, answered by the client

    func answer(_ question: Dialogs.Question) async -> String {
        journal.append(origin: "app", kind: "dialog", action: "asked",
                       args: ["dialog": question.kind, "title": question.title, "message": question.message,
                              "buttons": question.buttons])
        if let queued = queuedAnswer {
            queuedAnswer = nil
            return queued
        }
        return await withCheckedContinuation { pendingQuestion = (question, $0) }
    }

    func pickFolder(title: String) async -> String? {
        await pick(title: title, kind: "folder")
    }

    func pickFile(title: String) async -> String? {
        await pick(title: title, kind: "file")
    }

    /// A folder or a file the client answers with `picker.answer` (a path, or null for cancelled).
    private func pick(title: String, kind: String) async -> String? {
        journal.append(origin: "app", kind: "picker", action: "asked", args: ["title": title, "kind": kind])
        if let queued = queuedFolder {
            queuedFolder = nil
            return queued
        }
        pendingPickerKind = kind
        return await withCheckedContinuation { pendingPicker = (title, $0) }
    }

    // MARK: Menus

    /// A menu the app showed over `window`: its commands become `menu-item:<id>` controls there until one is chosen.
    private func offerMenu(_ window: String, _ entries: [MenuEntry]) {
        var controls: [ControlEntry] = []
        func add(_ entries: [MenuEntry]) {
            for entry in entries {
                switch entry {
                case .command(let command):
                    let id = "menu-item:\(command.id ?? command.text)"
                    var control = ControlEntry(key: UUID(), id: id, path: [id], window: window)
                    control.instance = EngineFinder.windows()[window].map(EngineFinder.instance) ?? "card"
                    control.text = command.text
                    control.enabled = command.isEnabled
                    control.state = ["isChecked": .bool(command.isChecked)]
                    control.actions = ControlActions(click: { [weak self] in
                        ControlRegistry.shared.clearVirtual()
                        self?.journal.append(origin: "engine", kind: "menu", action: "chosen",
                                             args: ["menu": window, "id": command.id ?? command.text])
                        command.run()
                    })
                    controls.append(control)
                case .submenu(_, let children):
                    add(children)
                case .separator:
                    break
                }
            }
        }
        add(entries)
        ControlRegistry.shared.setVirtual(controls)
        journal.append(origin: "app", kind: "menu", action: "shown", window: window)
    }
}
#endif
