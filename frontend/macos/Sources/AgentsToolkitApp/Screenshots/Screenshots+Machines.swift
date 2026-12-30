import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// `--screenshots`' remote agents (docs/remote-agents/ui.md): made-up servers laid over the demo backend (DemoMachines),
/// then the card with a server's tiles and sessions, Settings › Machines, the Subscriptions page on a server, each step of
/// the Add machine window (with a server part there already and a failed step), the Clean window and a folder's review,
/// into `macos-remote-*.png` (the Windows client's TrayController.Screenshots.Machines).
extension Screenshots {
    /// The settings window tall enough for the whole Machines page with a folder's details.
    private static let tallSettings = NSSize(width: AppWindows.settingsSize.width, height: 1420)

    /// - Parameter full: every screen (the dark run); else only the card, the page and the run (light) or the check, the
    ///   clean and the review (Russian), where the texts are longest.
    static func renderRemote(_ backend: RemoteBackend, snapshot: SessionsSnapshot, apps: LaunchAppsSnapshot,
                             name: String, full: Bool, to folder: URL) async throws
    {
        let now = Date()
        let appearance: NSAppearance.Name = name == "light" ? .aqua : .darkAqua
        let local = try await backend.api.machines.list().first ?? Machine(id: MachineIds.local, name: "workstation")
        let build = backend.build ?? "0.11.0+0000000"
        let machines = DemoMachines.machines(local, build: build, now: now)
        let state = DemoMachines.state(backend.state, now: now)
        let scan = DemoMachines.scan(snapshot, now: now)
        let folders = DemoMachines.folders(now: now)
        let file = { (kind: String) in folder.appendingPathComponent("macos-remote-\(kind)-\(name).png") }

        let card = CardModel(actions: NoActions())
        card.launchApps = apps
        card.machines = machines
        card.folders = folders
        card.apply(scan, state: state)
        // Tiles, not icons: a server's mark shows on a tile.
        card.chooseView(.row)
        card.select(SubscriptionKeys.of(DemoMachines.buildId, "main"))
        try render(CardView(model: card), appearance: appearance, to: file("card"))
        if full {
            card.select(SubscriptionKeys.of(DemoMachines.labId, "main"))
            try render(CardView(model: card), appearance: appearance, to: file("card-unreachable"))
        }

        try await renderMachinesPage(backend, machines: machines, state: state, scan: scan, folders: folders,
                                     appearance: appearance, full: full, file: file)
        try await renderAddMachine(build: build, texts: Texts.for(state.config.language), appearance: appearance,
                                   steps: full ? ["server", "hostkey", "access", "check", "install"]
                                       : name == "light" ? ["install"] : ["check"], file: file)
        if full {
            try await renderAddVariant(build: build, texts: Texts.for(state.config.language), olderThere: true,
                                       appearance: appearance, to: file("add-existing"))
            try await renderAddVariant(build: build, texts: Texts.for(state.config.language), olderThere: false,
                                       appearance: appearance, to: file("add-failed"))
        }
        if full || name == "ru" {
            try await renderClean(build: build, texts: Texts.for(state.config.language), appearance: appearance, file: file)
            try render(FolderReviewView(model: reviewModel(Texts.for(state.config.language))), appearance: appearance,
                       size: FolderReviewView.size, to: file("review"))
            let access = ServerAccessModel(offer: DemoMachines.access, machineName: "build box",
                                           texts: Texts.for(state.config.language))
            try render(ServerAccessView(model: access), appearance: appearance, size: ServerAccessView.size,
                       to: file("access"))
        }
    }

    private static func renderMachinesPage(_ backend: RemoteBackend, machines: [Machine], state: PublishedState,
                                           scan: SessionsSnapshot, folders: [FolderState],
                                           appearance: NSAppearance.Name, full: Bool, file: (String) -> URL)
        async throws
    {
        let none = NoActions()
        let settings = SettingsModel(actions: none, api: backend.api, machines: DemoMachineActions(build: ""),
                                     folders: none, memory: none, toolkit: none)
        settings.showMachines(machines)
        settings.apply(state, info: backend.info, snapshot: scan)
        settings.showFolders(folders)
        settings.showPage(.machines, machineId: DemoMachines.buildId)
        try await Task.sleep(for: .seconds(0.5))
        try render(SettingsView(model: settings), appearance: appearance, size: AppWindows.settingsSize,
                   to: file("machines"))
        settings.showFolder(machineId: DemoMachines.buildId, localFolder: DemoMachines.api)
        try render(SettingsView(model: settings), appearance: appearance, size: tallSettings, to: file("folders"))
        settings.showPage(.mutagen, machineId: nil)
        // After the page's own read, which has nothing to tell here.
        await settings.mutagen.read()
        settings.mutagen.show(DemoMachines.mutagen())
        try render(SettingsView(model: settings), appearance: appearance, size: AppWindows.settingsSize,
                   to: file("mutagen"))
        guard full else { return }
        settings.showPage(.machines, machineId: DemoMachines.labId)
        try render(SettingsView(model: settings), appearance: appearance, size: AppWindows.settingsSize,
                   to: file("machines-unreachable"))
        settings.showPage(.subscriptions, machineId: DemoMachines.buildId)
        try render(SettingsView(model: settings), appearance: appearance, size: AppWindows.settingsSize,
                   to: file("subscriptions"))
    }

    /// Each step of Add machine, driven through the model over made-up answers.
    private static func renderAddMachine(build: String, texts: Texts, appearance: NSAppearance.Name, steps: [String],
                                         file: (String) -> URL) async throws
    {
        let actions = DemoMachineActions(build: build)
        let model = AddMachineModel(actions: actions, texts: texts, agentsHere: [.claude, .codex])
        model.address = "203.0.113.10"
        model.login = "admin"
        let password = PasswordHolder()
        let view = { AddMachineView(model: model, password: password) }
        func step(_ name: String) throws {
            if steps.contains(name) {
                try render(view(), appearance: appearance, size: AddMachineView.size, to: file("add-\(name)"))
            }
        }
        try step("server")
        await model.next()
        try step("hostkey")
        await model.trust()
        model.name = "build box"
        try step("access")
        await model.check()
        try step("check")
        let running = Task { await model.setUp() }
        try await Task.sleep(for: .seconds(0.3))
        model.run.toggleOutput()
        try step("install")
        running.cancel()
    }

    /// The check step with a server part there, or the install step after a failure.
    private static func renderAddVariant(build: String, texts: Texts, olderThere: Bool, appearance: NSAppearance.Name,
                                         to file: URL) async throws
    {
        let actions = DemoMachineActions(build: build)
        actions.olderThere = olderThere
        actions.failSetUp = !olderThere
        let model = AddMachineModel(actions: actions, texts: texts, agentsHere: [.claude])
        model.address = "203.0.113.10"
        model.login = "admin"
        await model.next()
        await model.trust()
        model.name = "build box"
        await model.check()
        if !olderThere {
            await model.setUp()
            model.run.toggleOutput()
        }
        try render(AddMachineView(model: model, password: PasswordHolder()), appearance: appearance,
                   size: AddMachineView.size, to: file)
    }

    private static func renderClean(build: String, texts: Texts, appearance: NSAppearance.Name, file: (String) -> URL)
        async throws
    {
        let clean = CleanMachineModel(actions: DemoMachineActions(build: build), texts: texts, name: "build box",
                                      machineId: DemoMachines.buildId, session: nil)
        clean.toggleProjects()
        try render(CleanWindowView(model: clean, close: {}), appearance: appearance, size: CleanWindowView.size,
                   to: file("clean"))
        await clean.clean()
        try render(CleanWindowView(model: clean, close: {}), appearance: appearance, size: CleanWindowView.size,
                   to: file("clean-done"))
    }

    private static func reviewModel(_ texts: Texts) -> FolderReviewModel {
        let review = FolderReviewModel(review: DemoMachines.review(), machineName: "build box", forLaunch: true,
                                       texts: texts)
        review.ownPatterns = ".env\n.env.local"
        return review
    }
}
