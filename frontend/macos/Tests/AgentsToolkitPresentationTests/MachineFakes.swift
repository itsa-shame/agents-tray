import AgentsToolkitProtocol
import Foundation

@testable import AgentsToolkitPresentation

/// A run's answer that a test gives when it is ready: the call waits until `answer`.
@MainActor
final class RunGate {
    private var pending: CheckedContinuation<MachineRunOutcome, Never>?
    private var waiters: [CheckedContinuation<Void, Never>] = []

    func outcome() async -> MachineRunOutcome {
        await withCheckedContinuation { continuation in
            pending = continuation
            waiters.forEach { $0.resume() }
            waiters = []
        }
    }

    /// Returns once the run's call has been made.
    func asked() async {
        if pending != nil { return }
        await withCheckedContinuation { waiters.append($0) }
    }

    func answer(_ outcome: MachineRunOutcome) {
        pending?.resume(returning: outcome)
        pending = nil
    }
}

/// The machines' calls recorded and answered from what a test sets; runs answer at once, or when the test lets them
/// (`gate`).
@MainActor
final class FakeMachineActions: MachinesActions {
    let progress = RunProgressFeed()
    var offer = HostKeyOffer(address: "203.0.113.10", port: 22, trusted: false, keyType: "ssh-ed25519",
                             fingerprint: "SHA256:abc")
    var trustAnswers = true
    var keys = [
        PublicKeyFile(path: "/Users/user/.ssh/id_rsa.pub", type: "ssh-rsa", fingerprint: "SHA256:rsa",
                      identityFile: "/Users/user/.ssh/id_rsa"),
        PublicKeyFile(path: "/Users/user/.ssh/id_ed25519.pub", type: "ssh-ed25519", fingerprint: "SHA256:ed",
                      identityFile: "/Users/user/.ssh/id_ed25519")
    ]
    var probeAnswer = MachineProbe(session: "session-1", osName: "Ubuntu 26.04 LTS", cpu: "x86_64",
                                   rootAccess: .sudoPassword, freeMegabytes: 2048, missingPackages: ["tmux"])
    var gate: RunGate?
    var renameError: String?
    private(set) var logins: [SetupLogin] = []
    private(set) var setUps: [(run: String, session: String, request: SetupRequest)] = []
    private(set) var cleans: [(machineId: String?, session: String?, data: CleanData)] = []
    private(set) var ended: [String] = []
    private(set) var cancelled: [String] = []

    var thisBuild: String { "0.10.0+abc1234" }

    func report(_ progress: MachineProgress) {
        self.progress.report(progress)
    }

    func hostKey(address: String, port: Int) async throws -> HostKeyOffer {
        HostKeyOffer(address: address, port: port, trusted: offer.trusted, keyType: offer.keyType,
                     fingerprint: offer.fingerprint, failure: offer.failure)
    }

    func trustHostKey(address: String, port: Int, fingerprint: String) async throws -> HostKeyOffer {
        HostKeyOffer(address: address, port: port, trusted: trustAnswers, keyType: offer.keyType,
                     fingerprint: offer.fingerprint)
    }

    func publicKeys() async throws -> [PublicKeyFile] { keys }

    func createKey() async throws -> PublicKeyFile {
        PublicKeyFile(path: "/Users/user/.ssh/id_ed25519_agents_toolkit.pub", type: "ssh-ed25519", fingerprint: "SHA256:new",
                      identityFile: "/Users/user/.ssh/id_ed25519_agents_toolkit")
    }

    func probe(_ login: SetupLogin) async throws -> MachineProbe {
        logins.append(login)
        return probeAnswer
    }

    func setUp(run: String, session: String, request: SetupRequest) async throws -> MachineRunOutcome {
        setUps.append((run, session, request))
        return await answer()
    }

    func update(run: String, machineId: String) async throws -> MachineRunOutcome {
        await answer()
    }

    func clean(run: String, machineId: String?, session: String?, data: CleanData) async throws -> MachineRunOutcome {
        cleans.append((machineId, session, data))
        return await answer()
    }

    func cancel(run: String) async -> Bool {
        cancelled.append(run)
        return true
    }

    func endSession(_ session: String) {
        ended.append(session)
    }

    func rename(machineId: String, name: String) async -> String? { renameError }

    func remove(_ machine: Machine) async {}

    func pickKeyFile() async -> String? { "/Users/user/.ssh/admin_key" }

    func openAddMachine() {}

    func openClean(_ machine: Machine) {}

    private func answer() async -> MachineRunOutcome {
        guard let gate else { return MachineRunOutcome() }
        return await gate.outcome()
    }
}

/// The folder screens' calls, recorded.
@MainActor
final class FakeFolderActions: FoldersActions {
    private(set) var resolved: [FolderResolution] = []
    private(set) var saved: [[String]] = []
    private(set) var mapped: [String] = []

    func mapFolder(machineId: String) async { mapped.append(machineId) }

    func unmap(_ folder: FolderState) async {}

    func setIgnores(_ folder: FolderState, _ ignores: [String]) async -> String? {
        saved.append(ignores)
        return nil
    }

    func resolve(_ folder: FolderState, _ resolution: FolderResolution) async {
        resolved.append(resolution)
    }

    func exchange(_ folder: FolderState) async {}

    /// What `mutagen` answers; nil: the backend refuses.
    var mutagenInfo: MutagenInfo? = MutagenInfo(version: "0.18.1")

    func mutagen() async throws -> MutagenInfo {
        guard let mutagenInfo else { throw BackendError(.unavailable, "no backend") }
        return mutagenInfo
    }

    func openFolder(_ folder: String) {}
}

/// Made-up machines and folders: a server "build box" connected, "lab" unreachable.
enum MachineSamples {
    static let now = Date(timeIntervalSince1970: 1_794_916_800)
    static let local = Machine(id: MachineIds.local, name: "workstation")
    static let build = Machine(id: "build-box", name: "build box",
                               endpoint: SshEndpoint(address: "203.0.113.10", user: "agents-toolkit",
                                                     identityFile: "/Users/user/.ssh/id_ed25519"),
                               knownBuild: "0.10.0+abc1234", connection: MachineConnection(state: .connected, since: now))
    static let lab = Machine(id: "lab", name: "lab", endpoint: SshEndpoint(address: "198.51.100.7", port: 2222,
                                                                          user: "agents-toolkit"),
                             connection: MachineConnection(state: .unreachable, since: now, problem: .unreachable))

    static func folder(_ activity: FolderActivity, machineId: String = "build-box", local: String = "/Users/user/Projects/site",
                       server: String = "/home/agents-toolkit/projects/site-1", conflicts: [FolderConflict] = [],
                       problems: [FolderProblem] = [], ignores: [String] = [], progress: FolderProgress? = nil,
                       preparing: FolderPreparation? = nil) -> FolderState {
        FolderState(machineId: machineId, localFolder: local, serverFolder: server, activity: activity,
                    preparing: preparing, progress: progress, conflicts: conflicts, problems: problems,
                    ignores: ignores, repository: true)
    }

    static let conflict = FolderConflict(path: "README.md", kind: .bothChanged, local: FolderSide(kind: .file),
                                         server: FolderSide(kind: .file))
}
