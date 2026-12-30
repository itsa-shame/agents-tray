import AgentsToolkitProtocol
import Foundation

/// The Installations page's sheets (docs/settings-sheets/PLAN.md): Install… for an agent without installs, Switch
/// version… and Uninstall… for the selected install. Each runs what the page ran (a terminal on the machine shown) and
/// waits for the page's own scan to show the result.
extension SettingsModel {
    /// Install… : the agent shown has no install on the machine shown.
    public var canOpenInstall: Bool { !versions.hasInstalls }

    /// Switch version… and Uninstall… : an install is selected.
    public var canOpenInstallActions: Bool { versions.selected != nil }

    public func openInstall() {
        guard canOpenInstall else { return }
        let agent = shownVersionAgent
        let name = agent.displayName
        closeSheet()
        openSheet(VersionsSheet(kind: .install, texts: { [unowned self] in texts },
                                title: { Texts.format($0.installSheetTitle, name) },
                                canRun: { [unowned self] in versions.canInstall },
                                run: { [unowned self] in runInstall(agent) }))
    }

    public func openSwitch() {
        guard let install = versions.selected else { return }
        let name = install.agent.displayName
        closeSheet()
        openSheet(VersionsSheet(kind: .switchVersion, texts: { [unowned self] in texts },
                                title: { Texts.format($0.switchSheetTitle, name) },
                                canRun: { [unowned self] in versions.canSwitch },
                                run: { [unowned self] in runSwitch(install) }, subject: install.executable))
    }

    public func openUninstall() {
        guard let install = versions.selected else { return }
        let name = install.agent.displayName
        closeSheet()
        openSheet(VersionsSheet(kind: .uninstall, texts: { [unowned self] in texts },
                                title: { Texts.format($0.uninstallTitle, name) },
                                canRun: { [unowned self] in versions.canUninstall },
                                run: { [unowned self] in runUninstall(install) },
                                subject: Texts.format(texts.uninstallText, name, install.executable)))
    }

    /// The page was built again: an Installations sheet waiting for the scan looks again.
    func refreshVersionsSheet() {
        (sheet as? VersionsSheet)?.refresh()
    }

    /// A terminal installs the agent with the picked method; done once the scan finds an install of it.
    private func runInstall(_ agent: AgentKind) -> () -> String? {
        installAgent()
        return { [unowned self] in
            snapshot.of(agent).defaultInstall.map {
                Texts.format(texts.versionsInstalled, agent.displayName, $0.version ?? "")
            }
        }
    }

    /// A terminal moves the install to the picked version; done once the scan shows that version there.
    private func runSwitch(_ install: AgentInstall) -> () -> String? {
        guard let target = versions.target, versions.canSwitch else { return { nil } }
        switchVersion()
        return { [unowned self] in
            guard let now = snapshot.of(install.agent).find(install.executable),
                  Self.sameVersion(now.version, target)
            else { return nil }
            return Texts.format(texts.versionsSwitched, install.agent.displayName, target)
        }
    }

    /// A terminal removes the install; done once the scan no longer finds it.
    private func runUninstall(_ install: AgentInstall) -> () -> String? {
        guard versions.canUninstall else { return { nil } }
        uninstall()
        return { [unowned self] in
            snapshot.of(install.agent).find(install.executable) == nil
                ? Texts.format(texts.versionsUninstalled, install.agent.displayName, install.executable)
                : nil
        }
    }

    private static func sameVersion(_ found: String?, _ target: String) -> Bool {
        if found == target { return true }
        guard let have = SemanticVersion.parse(found), let want = SemanticVersion.parse(target) else { return false }
        return have == want
    }
}
