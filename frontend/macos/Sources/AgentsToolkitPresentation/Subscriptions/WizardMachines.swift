import AgentsToolkitProtocol
import Foundation

/// What the Add subscription window knows of the machines, as the app last had it: the machines (`machines.list` /
/// `machines.changed`, this computer first) and the last scan (agents installed and signed in, here and on each
/// connected server).
public struct MachineFacts: Sendable {
    public var machines: [Machine]
    public var scan: SessionsSnapshot?
    /// The subscriptions as published: each machine's master, which a new folder copies from.
    public var accounts: AccountsState?
    /// The shared toolkit is on: a new folder's form has its switch.
    public var toolkitEnabled: Bool

    public init(machines: [Machine] = [], scan: SessionsSnapshot? = nil, accounts: AccountsState? = nil,
                toolkitEnabled: Bool = false) {
        self.machines = machines
        self.scan = scan
        self.accounts = accounts
        self.toolkitEnabled = toolkitEnabled
    }

    public static let none = MachineFacts()
}

/// What the Add subscription window reads from `MachineFacts` about a machine (nil: this computer): whether the agent is
/// installed and signed in there, and whether the machine can be asked now. A server counts as known once it is
/// connected and its part of the scan has come. The Windows client's WizardMachines.
public enum WizardMachines {
    /// A stored server by its id; nil for this computer and for one no longer stored.
    public static func server(_ facts: MachineFacts, _ machineId: String?) -> Machine? {
        MachineIds.isLocal(machineId) ? nil : facts.machines.first { $0.id == machineId }
    }

    /// This computer always; a server while it is connected and the scan holds its part.
    public static func isReady(_ facts: MachineFacts, _ machineId: String?) -> Bool {
        if MachineIds.isLocal(machineId) { return true }
        guard let server = server(facts, machineId), MachineStates.isAvailable(server) else { return false }
        return facts.scan?.server(machineId) != nil
    }

    /// Whether the agent is installed there; nil while that is not known (no scan, a server not read yet).
    public static func isInstalled(_ facts: MachineFacts, _ machineId: String?, _ agent: AgentKind) -> Bool? {
        guard let scan = facts.scan else { return nil }
        if MachineIds.isLocal(machineId) { return scan.installed.contains(agent) }
        return isReady(facts, machineId) ? scan.installed(on: machineId).contains(agent) : nil
    }

    /// The agent's own login there, as the scan read it: Claude always; the main Codex or Antigravity subscription (its
    /// tile shows before the sign-in, so the tile does not count).
    public static func isSignedIn(_ facts: MachineFacts, _ machineId: String?, _ agent: AgentKind) -> Bool {
        agent == .claude || facts.scan?.signedIn(on: machineId).contains(agent) == true
    }

    /// This computer's host name, from the machines; empty while they are not read yet.
    public static func localName(_ facts: MachineFacts) -> String {
        facts.machines.first { $0.isLocal }?.name ?? ""
    }
}
