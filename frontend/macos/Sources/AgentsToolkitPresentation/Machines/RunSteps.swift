import AgentsToolkitProtocol
import Foundation

/// One step of a setup, an update or a clean as the run's list shows it: planned (no state yet), then as
/// `machines.progress` reported it, with the lines it printed (the last `maxLines`).
public struct RunStep: Sendable, Hashable {
    /// The output kept per step: enough for apt's and an installer's last screen.
    public static let maxLines = 400

    public let step: SetupStep
    public let agent: AgentKind?
    /// Nil while the step has not started.
    public let state: StepState?
    public let output: [String]
    public let failure: SetupFailure?

    public init(step: SetupStep, agent: AgentKind? = nil, state: StepState? = nil, output: [String] = [],
                failure: SetupFailure? = nil) {
        self.step = step
        self.agent = agent
        self.state = state
        self.output = output
        self.failure = failure
    }

    public func isStep(_ step: SetupStep, agent: AgentKind?) -> Bool {
        self.step == step && (step != .agent || self.agent == agent)
    }

    /// This step with a progress report applied: its state, a line added, its failure.
    public func with(_ progress: MachineProgress) -> RunStep {
        var lines = output
        if let line = progress.output, !line.isEmpty { lines.append(line) }
        if lines.count > Self.maxLines { lines.removeFirst(lines.count - Self.maxLines) }
        return RunStep(step: step, agent: agent, state: progress.state, output: lines,
                       failure: progress.failure ?? failure)
    }
}

/// The steps a run will report, in the order it runs them (docs/protocol/types.md, SetupStep), and the list as the
/// reports come: a setup prepares, adds packages, the agents' account, linger, the helper, uploads the server part,
/// installs each chosen agent, records and checks; an update looks, uploads, records, checks; a clean cleans and
/// confirms. A step reported that the plan lacks is added at the end, so nothing reported is lost.
public enum RunSteps {
    public static func setUp(_ agents: [AgentKind]) -> [RunStep] {
        [.prepare, .packages, .serviceUser, .linger, .helper, .upload].map { RunStep(step: $0) }
            + agents.map { RunStep(step: .agent, agent: $0) }
            + [RunStep(step: .record), RunStep(step: .verify)]
    }

    public static func update() -> [RunStep] {
        [.probe, .upload, .record, .verify].map { RunStep(step: $0) }
    }

    public static func clean() -> [RunStep] {
        [RunStep(step: .clean), RunStep(step: .confirm)]
    }

    /// The list with one report applied to its step (added last when the plan has none).
    public static func apply(_ steps: [RunStep], _ progress: MachineProgress) -> [RunStep] {
        guard let index = steps.firstIndex(where: { $0.isStep(progress.step, agent: progress.agent) }) else {
            return steps + [RunStep(step: progress.step, agent: progress.agent).with(progress)]
        }
        var next = steps
        next[index] = steps[index].with(progress)
        return next
    }

    /// The step that is running now, else the last one that reported, else the first.
    public static func current(_ steps: [RunStep]) -> RunStep? {
        steps.last { $0.state == .running } ?? steps.last { $0.state != nil } ?? steps.first
    }

    /// The step that failed, if one did.
    public static func failed(_ steps: [RunStep]) -> RunStep? {
        steps.first { $0.state == .failed }
    }

    /// "agent:Codex", "packages": the step, and an agent's step its agent (as the other clients name it).
    public static func key(_ step: RunStep) -> String {
        guard let agent = step.agent else { return step.step.rawValue }
        return "\(step.step.rawValue):\(agent.displayName)"
    }
}
