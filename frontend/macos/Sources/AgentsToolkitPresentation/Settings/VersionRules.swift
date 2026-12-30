import AgentsToolkitProtocol
import Foundation

/// A version as the agents number them: major.minor.patch with an optional pre-release tag ("v" or "rust-" before it
/// read too); a release sorts after its pre-releases.
public struct SemanticVersion: Sendable, Hashable, Comparable, CustomStringConvertible {
    public let major: Int
    public let minor: Int
    public let patch: Int
    public let prerelease: String?

    public static func parse(_ text: String?) -> SemanticVersion? {
        guard let text = text?.trimmingCharacters(in: .whitespaces),
              let match = text.firstMatch(of: /^(?:rust-)?v?(\d{1,6})\.(\d{1,6})\.(\d{1,6})(?:-([0-9A-Za-z]+(?:\.[0-9A-Za-z]+)*))?$/),
              let major = Int(match.1), let minor = Int(match.2), let patch = Int(match.3)
        else { return nil }
        return SemanticVersion(major: major, minor: minor, patch: patch, prerelease: match.4.map(String.init))
    }

    public static func < (left: SemanticVersion, right: SemanticVersion) -> Bool {
        if (left.major, left.minor, left.patch) != (right.major, right.minor, right.patch) {
            return (left.major, left.minor, left.patch) < (right.major, right.minor, right.patch)
        }
        switch (left.prerelease, right.prerelease) {
        case (nil, nil): return false
        case (nil, _): return false
        case (_, nil): return true
        case let (a?, b?): return a < b
        }
    }

    public var description: String {
        prerelease.map { "\(major).\(minor).\(patch)-\($0)" } ?? "\(major).\(minor).\(patch)"
    }
}

/// Who updates an install.
public enum UpdateOwner: Sendable { case agent, packageManager, user }

extension AgentInstall {
    /// Codex never replaces itself; Claude and agy do unless they came from a package manager.
    public var updates: UpdateOwner {
        switch method {
        case .homebrew, .winGet, .systemPackage: .packageManager
        case _ where agent == .codex: .user
        case .other: .user
        default: .agent
        }
    }
}

extension AgentInstalls {
    public var isEmpty: Bool { installs.isEmpty }

    /// The install the tray runs while none is chosen: the agent's own installer's place, else what PATH runs, else
    /// the first one found.
    public var defaultInstall: AgentInstall? {
        installs.first { [.native, .standalone, .script].contains($0.method) }
            ?? installs.first { install in onPath.map { Self.samePath(install.executable, $0) } ?? false }
            ?? installs.first
    }

    public func find(_ executable: String?) -> AgentInstall? {
        executable.flatMap { executable in installs.first { Self.samePath($0.executable, executable) } }
    }

    /// The install the tray runs: the chosen one while it exists, else the default.
    public func chosen(_ config: AppConfig) -> AgentInstall? {
        find(config.versions[agent]?.install) ?? defaultInstall
    }

    /// Paths compare without case on macOS (its usual file system).
    public static func samePath(_ first: String, _ second: String) -> Bool {
        trimmed(first).caseInsensitiveCompare(trimmed(second)) == .orderedSame
    }

    private static func trimmed(_ path: String) -> String {
        var path = path
        while path.hasSuffix("/") || path.hasSuffix("\\") { path.removeLast() }
        return path
    }
}

extension VersionsSnapshot {
    public func of(_ agent: AgentKind) -> AgentInstalls {
        installs.first { $0.agent == agent } ?? AgentInstalls(agent: agent, installs: [])
    }

    public func freeze(_ agent: AgentKind) -> FreezeState {
        freezes[agent] ?? FreezeState(isFrozen: false, places: [])
    }

    /// The snapshot with the freezes being written shown as written.
    public func withFreezes(_ written: [AgentKind: Bool]) -> VersionsSnapshot {
        var freezes = self.freezes
        for (agent, frozen) in written { freezes[agent] = FreezeState(isFrozen: frozen, places: freeze(agent).places) }
        return VersionsSnapshot(installs: installs, freezes: freezes)
    }
}

extension AgentFeed {
    /// A version list is fresh for an hour.
    public func isFresh(_ now: Date) -> Bool { now.timeIntervalSince(fetchedAt) < 3_600 }
}

extension SwitchPlan.Run {
    /// The command as a shell would show it.
    public var display: String {
        ([spec.fileName] + spec.arguments).map { part in
            let plain = !part.isEmpty && part.allSatisfy { $0.isLetter || $0.isNumber || "-_./:\\@=".contains($0) }
            return plain ? part : "'" + part.replacingOccurrences(of: "'", with: "'\\''") + "'"
        }.joined(separator: " ")
    }
}

extension VersionChoices {
    public var isEmpty: Bool { (installs ?? [:]).isEmpty && (freezes ?? [:]).isEmpty }

    public func installOf(_ agent: AgentKind) -> String? { installs?[agent] }

    public func freezeOf(_ agent: AgentKind) -> Bool? { freezes?[agent] }

    public func withInstall(_ agent: AgentKind, _ executable: String) -> VersionChoices {
        VersionChoices(installs: (installs ?? [:]).merging([agent: executable]) { $1 }, freezes: freezes)
    }

    public func withoutInstall(_ agent: AgentKind) -> VersionChoices {
        VersionChoices(installs: (installs ?? [:]).filter { $0.key != agent }, freezes: freezes)
    }

    public func withFreeze(_ agent: AgentKind, _ frozen: Bool) -> VersionChoices {
        VersionChoices(installs: installs, freezes: (freezes ?? [:]).merging([agent: frozen]) { $1 })
    }

    public func withoutFreeze(_ agent: AgentKind) -> VersionChoices {
        VersionChoices(installs: installs, freezes: (freezes ?? [:]).filter { $0.key != agent })
    }

    /// Without the installs that are the saved ones; nil when nothing is left.
    public func against(_ saved: AgentVersionPrefs) -> VersionChoices? {
        let changed = (installs ?? [:]).filter { entry in
            saved[entry.key]?.install?.caseInsensitiveCompare(entry.value) != .orderedSame
        }
        let choices = VersionChoices(installs: changed, freezes: freezes ?? [:])
        return choices.isEmpty ? nil : choices
    }
}

extension Texts {
    public func methodName(_ method: InstallMethod) -> String {
        switch method {
        case .native: methodNative
        case .npm: methodNpm
        case .bun: methodBun
        case .legacyLocal: methodLegacyLocal
        case .homebrew: methodHomebrew
        case .winGet: methodWinGet
        case .systemPackage: methodSystemPackage
        case .standalone: methodStandalone
        case .script: methodScript
        default: methodOther
        }
    }

    public func switchBlockText(_ block: SwitchBlock, _ tool: String?) -> String {
        switch block {
        case .homebrewKeepsNewest: switchHomebrew
        case .systemPackage: switchSystemPackage
        case .toolMissing: Texts.format(switchToolMissing, tool ?? "")
        default: switchUnknown
        }
    }

    public func uninstallBlockText(_ block: SwitchBlock, _ tool: String?) -> String {
        switch block {
        case .systemPackage: uninstallSystemPackage
        case .toolMissing: Texts.format(switchToolMissing, tool ?? "")
        default: uninstallUnknown
        }
    }

    /// What freezing writes for the agent, and where.
    public func freezeHelp(_ agent: AgentKind, places: [String]) -> String {
        guard !places.isEmpty else { return freezeNothing }
        switch agent {
        case .claude: return Texts.format(freezeClaudeHelp, places.joined(separator: ", "))
        case .codex: return Texts.format(freezeCodexHelp, places.filter { ($0 as NSString).lastPathComponent == "config.toml" }.count)
        case .antigravity: return Texts.format(freezeAgyHelp, places.joined(separator: ", "))
        }
    }
}
