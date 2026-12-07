import AgentsTrayProtocol
import Foundation

/// A version list as the page shows it: the list, whether it is being read, the last error.
public struct FeedView: Sendable {
    public var feed: AgentFeed?
    public var loading = false
    public var error: String?

    public static let none = FeedView()
}

/// An install's line of the table.
public struct InstallLine: Sendable, Hashable {
    public let executable: String
    public let method: String
    public let version: String
    public let isTray: Bool
    public let isOnPath: Bool
    public let isSelected: Bool
}

/// What the Installations page shows for one agent (C#'s VersionsPageView and VersionsPageModel together).
public struct VersionsPageModel: Sendable {
    public var lines: [InstallLine] = []
    public var choices: [(version: String, text: String)] = []
    public var target: String?
    public var tray: AgentInstall?
    public var selected: AgentInstall?
    public var installOptions: [(method: InstallMethod, text: String)] = []
    public var installMethod: InstallMethod?
    public var hasInstalls = false
    public var feedStatus = ""
    public var isFeedError = false
    public var canSwitch = false
    public var switchHelp = ""
    public var showStillUpdating = false
    public var freezeChecked = false
    public var canFreeze = false
    public var freezeHelp = ""
    public var freezePlaces = ""
    public var updatesNote = ""
    public var driftText = ""
    public var switchBackText = ""
    public var keepText = ""
    public var canSwitchBack = false
    public var canInstall = false
    public var installHelp = ""
    public var canUninstall = false
    public var uninstallHelp = ""
}

/// What the page is built from: the scan, the saved and drafted choices, the picks on the page, the feed, the plans
/// (nil while the backend is asked).
public struct VersionsPageInput {
    public var agent: AgentKind
    public var installs: AgentInstalls
    public var freeze: FreezeState
    public var saved: AgentVersionPref
    public var draftInstall: String?
    public var draftFreeze: Bool?
    public var switchInstall: String?
    public var target: String?
    public var feed: FeedView
    public var plan: (AgentInstall, String) -> SwitchPlan?
    public var texts: Texts
    public var installMethods: [InstallMethod]?
    public var installChoice: InstallMethod?
    public var installPlan: ((InstallMethod) -> SwitchPlan?)?
    public var uninstallPlan: ((AgentInstall) -> SwitchPlan?)?
}

public enum VersionsPage {
    public static func build(_ input: VersionsPageInput) -> VersionsPageModel {
        let t = input.texts
        let installs = input.installs
        let saved = installs.find(input.saved.install) ?? installs.defaultInstall
        let tray = installs.find(input.draftInstall) ?? saved
        let selected = installs.find(input.switchInstall) ?? tray
        var model = VersionsPageModel()
        model.lines = installs.installs.map { install in
            InstallLine(executable: install.executable, method: t.methodName(install.method),
                        version: install.version ?? "?", isTray: install == tray,
                        isOnPath: installs.onPath.map { AgentInstalls.samePath($0, install.executable) } ?? false,
                        isSelected: install == selected)
        }
        model.choices = choices(selected, input.feed.feed?.list, t)
        model.target = model.choices.contains { $0.version == input.target }
            ? input.target : selected?.version ?? model.choices.first?.version
        (model.canSwitch, model.switchHelp) = switchState(selected, model.target, input.plan, t)
        let frozen = input.draftFreeze ?? input.freeze.isFrozen
        model.tray = tray
        model.selected = selected
        model.hasInstalls = !installs.isEmpty
        model.feedStatus = feedStatus(input.feed, t)
        model.isFeedError = input.feed.error != nil
        model.showStillUpdating = model.canSwitch && selected?.updates == .agent && !frozen
        model.freezeChecked = frozen
        model.canFreeze = !input.freeze.places.isEmpty
        model.freezeHelp = !input.freeze.places.isEmpty || !installs.isEmpty
            ? t.freezeHelp(input.agent, places: input.freeze.places) : ""
        model.freezePlaces = input.freeze.places.joined(separator: "\n")
        model.updatesNote = updatesNote(tray, installs, t)
        if input.freeze.isFrozen, let pinned = input.saved.pinned, let now = tray?.version, now != pinned {
            model.driftText = Texts.format(t.frozenDrift, pinned, now)
            model.switchBackText = Texts.format(t.switchBack, pinned)
            model.keepText = Texts.format(t.keepVersion, now)
            if let tray, let plan = input.plan(tray, pinned), !plan.isUnsupported { model.canSwitchBack = true }
        }
        if installs.isEmpty { install(input, into: &model) }
        (model.canUninstall, model.uninstallHelp) = uninstall(selected, input.uninstallPlan, t)
        return model
    }

    private static func uninstall(_ install: AgentInstall?, _ plan: ((AgentInstall) -> SwitchPlan?)?, _ t: Texts)
        -> (Bool, String)
    {
        guard let install, let plan else { return (false, "") }
        switch plan(install) {
        case .run(let run)?: return (true, Texts.format(t.uninstallCommandHelp, run.display))
        case .removeFiles(let remove)?: return (true, Texts.format(t.uninstallRemovesHelp, remove.paths.joined(separator: ", ")))
        case .unsupported(let blocked)?: return (false, t.uninstallBlockText(blocked.reason, blocked.tool))
        default: return (false, "")
        }
    }

    private static func install(_ input: VersionsPageInput, into model: inout VersionsPageModel) {
        guard let methods = input.installMethods, !methods.isEmpty, let plan = input.installPlan else { return }
        let t = input.texts
        model.installOptions = methods.enumerated().map { index, method in
            (method, index == 0 ? Texts.format(t.installRecommended, t.methodName(method)) : t.methodName(method))
        }
        let picked = input.installChoice.flatMap { methods.contains($0) ? $0 : nil } ?? methods[0]
        model.installMethod = picked
        switch plan(picked) {
        case .run(let run)?:
            model.canInstall = true
            model.installHelp = Texts.format(t.installCommandHelp, run.display)
        case .unsupported(let blocked)?:
            model.installHelp = t.switchBlockText(blocked.reason, blocked.tool)
        default:
            break
        }
    }

    private static func choices(_ install: AgentInstall?, _ feed: VersionList?, _ t: Texts) -> [(version: String, text: String)] {
        guard let install else { return [] }
        let all = (feed?.versions ?? []) + install.keptVersions + (install.version.map { [$0] } ?? [])
        let versions = Set(all.compactMap(SemanticVersion.parse)).sorted(by: >).map(\.description)
        return versions.map { version in
            (version, version == install.version ? Texts.format(t.versionInstalled, version)
                : install.keptVersions.contains(version) ? Texts.format(t.versionOnDisk, version) : version)
        }
    }

    private static func switchState(_ install: AgentInstall?, _ target: String?, _ plan: (AgentInstall, String) -> SwitchPlan?,
                                    _ t: Texts) -> (Bool, String)
    {
        guard let install, let target else { return (false, "") }
        let same = target == install.version
        switch plan(install, target) {
        case .unsupported(let blocked)?: return (false, t.switchBlockText(blocked.reason, blocked.tool))
        case _ where same: return (false, "")
        case .run(let run)?: return (true, Texts.format(t.switchCommandHelp, run.display))
        case .replaceAgy(let replace)?: return (true, Texts.format(t.switchAgyHelp, replace.executable))
        default: return (false, "")
        }
    }

    private static func feedStatus(_ feed: FeedView, _ t: Texts) -> String {
        if feed.loading { return t.feedLoading }
        if let error = feed.error { return Texts.format(t.feedError, error) }
        guard let fetched = feed.feed else { return "" }
        var parts: [String] = []
        if let latest = fetched.list.latest { parts.append(Texts.format(t.feedLatest, latest)) }
        if let stable = fetched.list.stable { parts.append(Texts.format(t.feedStable, stable)) }
        let formatter = DateFormatter()
        formatter.dateFormat = "HH:mm"
        parts.append(Texts.format(t.feedChecked, formatter.string(from: fetched.fetchedAt)))
        return parts.joined(separator: " · ")
    }

    private static func updatesNote(_ tray: AgentInstall?, _ installs: AgentInstalls, _ t: Texts) -> String {
        var notes: [String] = []
        if tray?.updates == .packageManager, let tray {
            notes.append(Texts.format(t.updatedByPackageManager, t.methodName(tray.method)))
        } else if tray?.updates == .user {
            notes.append(t.updatedByUser)
        }
        if let daemon = installs.daemonVersion { notes.append(Texts.format(t.codexDaemon, daemon)) }
        return notes.joined(separator: " ")
    }
}

extension SwitchPlan {
    public var isUnsupported: Bool {
        if case .unsupported = self { return true }
        return false
    }
}
