import AgentsToolkitProtocol
import Foundation

/// A line of a probe's findings: what ("System:") and what was found ("Ubuntu 26.04 LTS (x86_64)").
public struct ProbeFinding: Sendable, Hashable {
    public let label: String
    public let value: String

    public init(label: String, value: String) {
        self.label = label
        self.value = value
    }
}

/// What a probe found, as the Add machine window's check lists it (docs/remote-agents/PLAN.md, Setting a machine up,
/// step 3): the system, how the login reaches root, the free space, and what setup will install — the packages the
/// server lacks, the tray's server part and the agents chosen. What a probe could not tell is left out.
public enum ProbeFindings {
    private static let bytesPerMegabyte = 1024 * 1024

    public static func of(_ probe: MachineProbe, agents: [AgentKind], texts: Texts) -> [ProbeFinding] {
        var findings: [ProbeFinding] = []
        if let system = systemText(probe) { findings.append(ProbeFinding(label: texts.findingSystem, value: system)) }
        if let root = probe.rootAccess {
            findings.append(ProbeFinding(label: texts.findingRoot, value: texts.rootAccessText(root)))
        }
        if probe.freeMegabytes > 0 {
            findings.append(ProbeFinding(label: texts.findingSpace,
                                         value: Formatting.size(probe.freeMegabytes * bytesPerMegabyte, texts)))
        }
        findings.append(ProbeFinding(label: texts.findingInstall, value: installText(probe, agents: agents, texts: texts)))
        return findings
    }

    /// "Ubuntu 26.04 LTS (x86_64)": the release's own name, else its id and version; the processor after it.
    public static func systemText(_ probe: MachineProbe) -> String? {
        let name = probe.osName.flatMap { $0.isEmpty ? nil : $0 }
            ?? [probe.osId, probe.osVersion].compactMap { $0 }.filter { !$0.isEmpty }.joined(separator: " ")
        if name.isEmpty { return probe.cpu }
        guard let cpu = probe.cpu, !cpu.isEmpty else { return name }
        return "\(name) (\(cpu))"
    }

    /// "packages: tmux, git; the tray's server part (account agents-toolkit); Claude, Codex".
    public static func installText(_ probe: MachineProbe, agents: [AgentKind], texts: Texts) -> String {
        var parts: [String] = []
        if !probe.missingPackages.isEmpty {
            parts.append(Texts.format(texts.installPackages, probe.missingPackages.joined(separator: ", ")))
        }
        parts.append(texts.installServerPart)
        if !agents.isEmpty { parts.append(agents.map(\.displayName).joined(separator: ", ")) }
        return parts.joined(separator: "; ")
    }
}

/// What the existing-install choice offers besides Clean first (decision 20).
public enum ExistingAction: Sendable, Hashable {
    /// This install's part of an older build: a setup through the session updates it in place.
    case updateInPlace
    /// This install's part of this build, or one left half-way: a setup through the session repairs it.
    case setUpAgain
    /// Another install's, a broken one, or a newer build: only a clean helps.
    case cleanOnly
}

/// Decision 20 of docs/remote-agents/PLAN.md: what Add machine offers for a server part that is there already. This
/// install's part of an older build is updated in place (a setup through the session); this install's of this build,
/// or one a setup or clean left half-way, is set up again; another install's, a broken one and a newer build than this
/// tray are cleaned first. Clean is always offered.
public enum ExistingInstallChoices {
    public static func setUpAction(_ kind: ExistingInstallKind) -> ExistingAction {
        switch kind {
        case .older: .updateInPlace
        case .current, .incomplete: .setUpAgain
        case .newer, .foreign, .broken: .cleanOnly
        }
    }

    /// Whether the probe leaves a choice to the user (a part there), or only a refusal or a clear way on.
    public static func asksForChoice(_ probe: MachineProbe) -> Bool {
        probe.existing != nil && probe.session != nil
    }
}
