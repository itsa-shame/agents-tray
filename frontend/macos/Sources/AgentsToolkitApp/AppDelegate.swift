import AgentsToolkitProtocol
import AppKit

/// The application's delegate: opens the log, keeps one app per data folder, installs the helper, connects the backend
/// and puts the status item up; on quit the backend is told to exit first.
@MainActor
public final class AppDelegate: NSObject, NSApplicationDelegate {
    private static let shutdownWait: Duration = .seconds(1)
    private static let keptLogs = 7

    private(set) var tray: TrayController?
    private var backend: RemoteBackend?
    private var instance: SingleInstance?
    /// Called once the tray is up (the test engine starts then).
    var onTrayReady: ((TrayController) -> Void)?

    public override init() {
        super.init()
    }

    public func applicationDidFinishLaunching(_ notification: Notification) {
        let paths = AppPaths.current()
        ClientLog.shared.open(folder: paths.logDir)
        Self.pruneLogs(paths.logDir)
        ClientLog.shared.information("app: start, version \(AppBuild.version), build \(AppBuild.build ?? "package")")
        let start = StartOptions.parse()
        #if AGENTS_TOOLKIT_TEST_ENGINE
        Engine.startIfAsked()
        if let engine = Engine.current {
            AppEvents.note = { kind, action, window in engine.journal.append(origin: "app", kind: kind, action: action, window: window) }
            onTrayReady = { engine.attach($0) }
        }
        #endif
        Task { await self.start(start, paths: paths) }
    }

    public func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        instance?.release()
        guard let backend else { return .terminateNow }

        Task {
            tray?.stop()
            await backend.shutdown(wait: Self.shutdownWait)
            self.backend = nil
            ClientLog.shared.information("app: exit")
            sender.reply(toApplicationShouldTerminate: true)
        }
        return .terminateLater
    }

    /// Quits from the run loop, not from inside a task on the main actor: `terminate` waits for the reply in a nested
    /// run loop, and the task that shuts the backend down could not run while the caller's task holds the main actor.
    public static func quitSoon() {
        NSApp.perform(#selector(NSApplication.terminate(_:)), with: nil, afterDelay: 0)
    }

    private func start(_ start: StartOptions, paths: AppPaths) async {
        if start.requestAutomation {
            await AutomationRequest.run(answersFile: start.answersFile)
            return Self.quitSoon()
        }
        if start.screenshots == nil && !start.demo {
            instance = SingleInstance.acquire(paths: paths, message: start.exit ? .exit : .show) { message in
                Task { @MainActor in self.deliver(message) }
            }
            guard instance != nil, !start.exit else { return Self.quitSoon() }
            HelperSetup.start(paths: paths)
        }
        do {
            let backend = try await RemoteBackend.connect(options: start.backendOptions(paths: paths))
            self.backend = backend
            if let folder = start.screenshots {
                await Screenshots.run(folder: folder, backend: backend)
                return Self.quitSoon()
            }
            let tray = TrayController(backend: backend)
            tray.actions.focusTerminal = { await SessionFocus.focus(pid: $0) }
            self.tray = tray
            tray.start(showCard: start.show)
            onTrayReady?(tray)
        } catch {
            ClientLog.shared.error("backend: could not connect: \(error.localizedDescription)")
            presentStartFailure(error)
        }
    }

    /// A later start's word: open the card, or quit.
    private func deliver(_ message: SingleInstance.Message) {
        switch message {
        case .show: tray?.showCard()
        case .exit: Self.quitSoon()
        }
    }

    private func presentStartFailure(_ error: any Error) {
        let alert = NSAlert()
        alert.messageText = "Agents Toolkit could not start its backend"
        alert.informativeText = error.localizedDescription
        alert.alertStyle = .critical
        NSApp.activate()
        alert.runModal()
        Self.quitSoon()
    }

    /// Keeps the newest app logs.
    private static func pruneLogs(_ folder: URL) {
        let files = (try? FileManager.default.contentsOfDirectory(at: folder, includingPropertiesForKeys: nil)) ?? []
        let logs = files.filter { $0.lastPathComponent.hasPrefix("app-") && $0.pathExtension == "log" }
            .sorted { $0.lastPathComponent > $1.lastPathComponent }
        for old in logs.dropFirst(keptLogs) { try? FileManager.default.removeItem(at: old) }
    }
}
