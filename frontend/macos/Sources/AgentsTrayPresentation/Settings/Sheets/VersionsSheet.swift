import Foundation
import Observation

/// An Installations sheet (docs/settings-sheets/PLAN.md; the Windows client's VersionsSheetViewModel): its first step
/// picks what runs (the install method, the version, or only what removing the install does) with the command it runs;
/// its action opens a terminal doing it, and the second step waits for the page's scan to show the result. Close is
/// offered all the time: the terminal goes on without the sheet. The picks and the plans are the settings' own.
@MainActor
@Observable
public final class VersionsSheet: SettingsSheet {
    public enum Kind: Sendable {
        /// Installs the agent, which has no install on the machine shown.
        case install
        /// Moves the selected install to another version.
        case switchVersion
        /// Removes the selected install.
        case uninstall
    }

    public let kind: Kind
    /// What the first step is about: the install switched, or what removing it does; empty for an install.
    public let subject: String
    /// The result once the scan shows it; nil while waiting.
    public private(set) var doneText: String?
    public var onClose: (() -> Void)?
    @ObservationIgnored private let texts: () -> Texts
    @ObservationIgnored private let titleText: (Texts) -> String
    @ObservationIgnored private let canRun: () -> Bool
    @ObservationIgnored private let run: () -> () -> String?
    @ObservationIgnored private var waiting: (() -> String?)?
    private var running = false
    private var closed = false

    /// - Parameters:
    ///   - title: the sheet's title in the language given.
    ///   - canRun: the picks can run now (a method's tool is there, a plan says the switch can run).
    ///   - run: opens the terminal; returns what tells the result once the scan shows it (nil until then).
    ///   - subject: the install switched, or what removing it does; empty for an install.
    public init(kind: Kind, texts: @escaping () -> Texts, title: @escaping (Texts) -> String,
                canRun: @escaping () -> Bool, run: @escaping () -> () -> String?, subject: String = "")
    {
        self.kind = kind
        self.texts = texts
        titleText = title
        self.canRun = canRun
        self.run = run
        self.subject = subject
    }

    /// The first step: what runs.
    public var isChoiceStep: Bool { !running }

    public var id: String {
        switch kind {
        case .install: "install"
        case .switchVersion: "switch"
        case .uninstall: "uninstall"
        }
    }

    public var title: String { titleText(texts()) }

    public var steps: [SheetStep] {
        let texts = texts()
        let names: [(key: String, name: String)] = switch kind {
        case .install: [("Method", texts.versionsStepMethod), ("Install", texts.versionsStepInstall)]
        case .switchVersion: [("Version", texts.versionsStepVersion), ("Switch", texts.versionsStepSwitch)]
        case .uninstall: [("Check", texts.versionsStepCheck), ("Uninstall", texts.versionsStepUninstall)]
        }
        return SheetStep.path(names, at: running ? 1 : 0)
    }

    public var canGoBack: Bool { false }

    public var primaryText: String? {
        guard !running else { return nil }
        return switch kind {
        case .install: texts().versionsInstallRun
        case .switchVersion: texts().versionsSwitchRun
        case .uninstall: texts().uninstallConfirm
        }
    }

    public var primaryId: String { "versions-\(id)-run" }
    public var canPrimary: Bool { !running && canRun() }
    public var closeText: String { running ? texts().close : texts().cancel }

    public var busyText: String? {
        guard running, doneText == nil else { return nil }
        return switch kind {
        case .install: texts().versionsWaitInstall
        case .switchVersion: texts().versionsWaitSwitch
        case .uninstall: texts().versionsWaitUninstall
        }
    }

    /// The page was built again (a scan, a feed, a plan): a wait may end.
    public func refresh() {
        if doneText == nil, let waiting { doneText = waiting() }
    }

    public func back() {}

    public func primary() {
        guard canPrimary else { return }
        waiting = run()
        running = true
        refresh()
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }
}
