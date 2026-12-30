// The types of a server's setup, update and clean runs (docs/protocol/types.md), kept in step with C#'s
// AgentsToolkit.Domain.Machines by hand: the steps and their progress, the failures, the outcomes, the stored servers'
// change; the comment over each names its C# type. What comes before a run is in MachineSetup.swift.

import Foundation

/// AgentsToolkit.Domain.Machines.CleanData: the data a clean removes besides the server part (the clean dialog's
/// checkboxes, all ticked by default). With all three the service user and its home go too.
public struct CleanData: WireModel {
    /// The agents' sign-ins and the server part's subscriptions.
    public let signIns: Bool
    /// The agents' sessions and transcripts, the status records.
    public let transcripts: Bool
    /// The copies of local folders (`~/projects`).
    public let projects: Bool

    /// Everything: the service user is removed too.
    public static let everything = CleanData(signIns: true, transcripts: true, projects: true)

    public init(signIns: Bool, transcripts: Bool, projects: Bool) {
        self.signIns = signIns
        self.transcripts = transcripts
        self.projects = projects
    }

    /// Whether all three go, and the service user with them (not written: the three say it).
    public var isEverything: Bool { signIns && transcripts && projects }

    private enum CodingKeys: String, CodingKey {
        case signIns
        case transcripts
        case projects
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        signIns = try container.decode(Bool.self, forKey: .signIns)
        transcripts = try container.decode(Bool.self, forKey: .transcripts)
        projects = try container.decode(Bool.self, forKey: .projects)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(signIns, forKey: .signIns)
        try container.encode(transcripts, forKey: .transcripts)
        try container.encode(projects, forKey: .projects)
    }
}

/// AgentsToolkit.Domain.Machines.MachineProgress: a step of a run as it goes (`machines.progress`).
public struct MachineProgress: WireModel {
    /// The run's id, as the client chose it.
    public let run: String
    public let step: SetupStep
    public let state: StepState
    /// The agent of an `agent` step.
    public let agent: AgentKind?
    /// A line the step printed (raw, scrubbed of the password; the backend sends one notification a line); nil for none.
    public let output: String?
    /// Why the step failed (`failed`).
    public let failure: SetupFailure?

    public init(run: String, step: SetupStep, state: StepState, agent: AgentKind? = nil, output: String? = nil,
                failure: SetupFailure? = nil) {
        self.run = run
        self.step = step
        self.state = state
        self.agent = agent
        self.output = output
        self.failure = failure
    }

    private enum CodingKeys: String, CodingKey {
        case run
        case step
        case state
        case agent
        case output
        case failure
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        run = try container.decode(String.self, forKey: .run)
        step = try container.decode(SetupStep.self, forKey: .step)
        state = try container.decode(StepState.self, forKey: .state)
        agent = try container.decodeIfPresent(AgentKind.self, forKey: .agent)
        output = try container.decodeIfPresent(String.self, forKey: .output)
        failure = try container.decodeIfPresent(SetupFailure.self, forKey: .failure)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(run, forKey: .run)
        try container.encode(step, forKey: .step)
        try container.encode(state, forKey: .state)
        try container.encodeIfPresent(agent, forKey: .agent)
        try container.encodeIfPresent(output, forKey: .output)
        try container.encodeIfPresent(failure, forKey: .failure)
    }
}

/// AgentsToolkit.Domain.Machines.MachineRunOutcome: how a setup, an update or a clean ended.
public struct MachineRunOutcome: WireModel {
    /// The machine as stored now (setup, update); nil after a clean and when the run failed.
    public let machine: Machine?
    /// Why the run failed; nil when it ended well.
    public let failure: SetupFailure?
    /// Packages the install had added that a clean kept, because something else came to need them.
    public let keptPackages: [String]

    public init(machine: Machine? = nil, failure: SetupFailure? = nil, keptPackages: [String] = []) {
        self.machine = machine
        self.failure = failure
        self.keptPackages = keptPackages
    }

    /// Whether the run ended well (not written: no failure says it).
    public var succeeded: Bool { failure == nil }

    private enum CodingKeys: String, CodingKey {
        case machine
        case failure
        case keptPackages
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        machine = try container.decodeIfPresent(Machine.self, forKey: .machine)
        failure = try container.decodeIfPresent(SetupFailure.self, forKey: .failure)
        keptPackages = try container.decodeIfPresent([String].self, forKey: .keptPackages) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(machine, forKey: .machine)
        try container.encodeIfPresent(failure, forKey: .failure)
        try container.encode(keptPackages, forKey: .keptPackages)
    }
}

/// AgentsToolkit.Domain.Machines.MachinesChange: the stored servers changed (`machines.changed`); the machines as
/// `machines.list` gives them now.
public struct MachinesChange: WireModel {
    public let machines: [Machine]

    public init(machines: [Machine]) {
        self.machines = machines
    }

    private enum CodingKeys: String, CodingKey {
        case machines
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        machines = try container.decodeIfPresent([Machine].self, forKey: .machines) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(machines, forKey: .machines)
    }
}

/// AgentsToolkit.Domain.Machines.SetupFailure: why a host-key read, a probe or a run failed.
public struct SetupFailure: WireModel {
    public let reason: SetupFailureReason
    /// The raw text behind it (ssh's or the server's last lines, scrubbed of the password); never prose.
    public let detail: String
    /// The step it failed in; nil outside a run's steps.
    public let step: SetupStep?

    public init(reason: SetupFailureReason, detail: String, step: SetupStep? = nil) {
        self.reason = reason
        self.detail = detail
        self.step = step
    }

    private enum CodingKeys: String, CodingKey {
        case reason
        case detail
        case step
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        reason = try container.decode(SetupFailureReason.self, forKey: .reason)
        detail = try container.decode(String.self, forKey: .detail)
        step = try container.decodeIfPresent(SetupStep.self, forKey: .step)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(reason, forKey: .reason)
        try container.encode(detail, forKey: .detail)
        try container.encodeIfPresent(step, forKey: .step)
    }
}

/// AgentsToolkit.Domain.Machines.SetupFailureReason: typed, so that each client words it in its own texts.
public enum SetupFailureReason: String, WireEnum {
    case sshMissing
    case hostKeyUnknown
    case hostKeyChanged
    case authenticationFailed
    case passwordExpired
    case unreachable
    case sudoMissing
    case sudoPasswordNeeded
    case wrongPassword
    case notAllowed
    case requireTty
    case unsupportedOs
    case unsupportedArchitecture
    case oldGlibc
    case lowSpace
    case serviceUserTaken
    case foreignInstall
    case newerInstall
    case brokenInstall
    case notInstalled
    case archiveMissing
    case archiveDamaged
    case stepFailed
    case buildMismatch
    case verifyFailed
    case helperRefused
    case sessionExpired
    case busy
    case cancelled
    case failed
}

/// AgentsToolkit.Domain.Machines.SetupStep: the steps of a setup, an update and a clean.
public enum SetupStep: String, WireEnum {
    case probe
    case prepare
    case packages
    case serviceUser
    case linger
    case helper
    case upload
    case agent
    case record
    case verify
    case clean
    case confirm
}

/// AgentsToolkit.Domain.Machines.StepState
public enum StepState: String, WireEnum {
    case running
    case done
    case skipped
    case unavailable
    case failed
}
