import AgentsToolkitProtocol
import Foundation

/// What the machines' screens ask of the app (its actions over the backend's `machines.*`): the calls of adding,
/// updating and cleaning a server, which throw the backend's error for the screen to word, the questions and pickers,
/// and the runs' progress. Called on the main actor.
@MainActor
public protocol MachinesActions: AnyObject {
    /// This tray's build (`<Version>+<commit>`): what an update puts on a server.
    var thisBuild: String { get }
    /// Every run's steps as they go (`machines.progress`); a screen's run follows its own.
    var progress: RunProgressFeed { get }

    func hostKey(address: String, port: Int) async throws -> HostKeyOffer
    func trustHostKey(address: String, port: Int, fingerprint: String) async throws -> HostKeyOffer
    func publicKeys() async throws -> [PublicKeyFile]
    func createKey() async throws -> PublicKeyFile
    /// The probe with the setup login, whose password lives for this call only.
    func probe(_ login: SetupLogin) async throws -> MachineProbe
    func setUp(run: String, session: String, request: SetupRequest) async throws -> MachineRunOutcome
    func update(run: String, machineId: String) async throws -> MachineRunOutcome
    func clean(run: String, machineId: String?, session: String?, data: CleanData) async throws -> MachineRunOutcome
    /// Cancels a run; false when none was (it ended, or the backend could not be asked: logged).
    func cancel(run: String) async -> Bool
    /// The setup session is not needed any more (the window closed): its password is forgotten.
    func endSession(_ session: String)
    /// Renames a stored server; the error text, or nil when it was renamed.
    func rename(machineId: String, name: String) async -> String?
    /// After a question, forgets a stored server here (nothing on it changes).
    func remove(_ machine: Machine) async
    /// A private key file the user picks; nil when they cancel.
    func pickKeyFile() async -> String?
    /// The Add machine window (opened, or brought forward).
    func openAddMachine()
    /// The Clean window of a stored server.
    func openClean(_ machine: Machine)
}

/// The runs' progress handed on to the screens that follow a run: each `machines.progress` goes to every run model
/// still alive, which keeps its own run's reports only.
@MainActor
public final class RunProgressFeed {
    private final class Follower {
        weak var run: RunModel?

        init(_ run: RunModel) {
            self.run = run
        }
    }

    private var followers: [Follower] = []

    public init() {}

    public func follow(_ run: RunModel) {
        followers = followers.filter { $0.run != nil && $0.run !== run } + [Follower(run)]
    }

    /// The screen closed: its run's reports are not followed any more (the run itself goes on in the backend).
    public func stopFollowing(_ run: RunModel) {
        followers = followers.filter { $0.run != nil && $0.run !== run }
    }

    public func report(_ progress: MachineProgress) {
        for follower in followers { follower.run?.apply(progress) }
    }
}
