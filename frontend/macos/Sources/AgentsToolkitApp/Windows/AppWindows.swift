import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// The history and settings windows: made when first asked for, brought forward when asked again, let go when closed.
@MainActor
final class AppWindows {
    static let historySize = NSSize(width: 720, height: 600)
    static let settingsSize = NSSize(width: 1040, height: 700)

    let history: HistoryModel
    let settings: SettingsModel
    /// Add machine, Clean and a folder's review.
    let machines: MachineWindows
    let memory: MemoryWindow
    /// The last scan (running sessions are left out of the history; it says whether to name agents).
    var lastSnapshot: () -> SessionsSnapshot? = { nil }

    private let backend: RemoteBackend
    /// The settings' sheet, a sheet of the settings window.
    private let sheets: SettingsSheetPresenter
    private var historyWindow: PanelWindow?
    private var settingsWindow: PanelWindow?
    private var historyRequest = 0

    init(backend: RemoteBackend, actions: AppActions) {
        self.backend = backend
        history = HistoryModel(actions: actions)
        settings = SettingsModel(actions: actions, api: backend.api, machines: actions, folders: actions, memory: actions,
                                 toolkit: actions)
        sheets = SettingsSheetPresenter(settings: settings)
        machines = MachineWindows(backend: backend, actions: actions)
        memory = MemoryWindow(backend: backend, actions: actions)
    }

    /// The open windows by the engine's names.
    var open: [String: NSWindow] {
        var windows: [String: NSWindow] = [:]
        if let historyWindow, historyWindow.isVisible { windows["history"] = historyWindow }
        if let settingsWindow, settingsWindow.isVisible { windows["settings"] = settingsWindow }
        if let browser = memory.window, browser.isVisible { windows["memory-browser"] = browser }
        return windows.merging(machines.open) { own, _ in own }
    }

    func stateChanged() {
        history.apply(backend.state)
        settings.apply(backend.state, info: backend.info, snapshot: lastSnapshot())
        machines.retext()
        memory.retext()
    }

    /// After every scan: an open settings window takes the fresh subscriptions and agents (and the Installations page
    /// scans again when its last scan is old).
    func scanned() {
        if settingsWindow != nil { settings.apply(backend.state, info: backend.info, snapshot: lastSnapshot()) }
        machines.factsChanged()
    }

    func showHistory() {
        if let historyWindow {
            historyWindow.present()
            return
        }
        let texts = Texts.for(backend.state.config.language)
        history.begin(texts)
        history.apply(backend.state)
        let instance = UUID().uuidString
        let window = PanelWindow(name: "history", instance: instance, title: texts.searchSessions, size: Self.historySize,
                                 content: HistoryView(instance: instance, model: history))
        window.onClose = { [weak self] in self?.historyWindow = nil }
        history.close = { [weak window] in window?.close() }
        historyWindow = window
        window.present()
        Task { await loadHistory() }
    }

    func showSettings(_ page: SettingsPage?) {
        settings.apply(backend.state, info: backend.info, snapshot: lastSnapshot())
        settings.open(page: page)
        if let settingsWindow {
            settingsWindow.present()
            return
        }
        let instance = UUID().uuidString
        let window = PanelWindow(name: "settings", instance: instance, title: settings.texts.settings,
                                 size: Self.settingsSize, content: SettingsView(instance: instance, model: settings))
        window.onClose = { [weak self] in
            self?.sheets.detach()
            self?.settings.closed()
            self?.settingsWindow = nil
        }
        settings.close = { [weak window] in window?.close() }
        settingsWindow = window
        window.present()
        sheets.attach(window)
    }

    /// The settings on `page` with `machineId` chosen there (Subscriptions, Installations, Machines).
    func showSettings(_ page: SettingsPage, machineId: String?) {
        showSettings(page)
        settings.showPage(page, machineId: machineId)
    }

    /// The settings on one of a server's folders (a session's Resolve).
    func showFolder(machineId: String, localFolder: String) {
        showSettings(.machines)
        settings.showFolder(machineId: machineId, localFolder: localFolder)
    }

    /// The settings on the Method page of `agent`'s subscription `accountId`.
    func showMethods(of agent: AgentKind, accountId: String) {
        showSettings(.method)
        settings.showMethodsOf(agent, accountId)
    }

    private func loadHistory() async {
        historyRequest += 1
        let request = historyRequest
        let snapshot = lastSnapshot()
        let running = (snapshot?.sessions ?? []).map(\.sessionId)
        do {
            let sessions = try await backend.api.sessions.history(excludeIds: running, max: HistoryModel.sessionCount)
            guard request == historyRequest, historyWindow != nil else { return }
            history.load(sessions, texts: Texts.for(backend.state.config.language), now: Date(),
                         showAgent: (snapshot?.installed.count ?? 1) > 1)
            settings.knownFolders(history.folders)
        } catch {
            ClientLog.shared.error("history: \(error.localizedDescription)")
            history.fail(Texts.for(backend.state.config.language).readError)
        }
    }
}
