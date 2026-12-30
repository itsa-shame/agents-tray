import AgentsToolkitProtocol

/// The sessions whose turn ended since the user last looked at the card: the menu-bar icon's green lamp (the Windows
/// client's Common/Shell/FinishedTurns.cs). Fed with every scan; the next turn of the session, its end or the opened card
/// takes it off.
public struct FinishedTurns: Sendable, Equatable {
    private struct Key: Hashable, Sendable {
        let machine: String?
        let pid: Int
    }

    private let finished: Set<Key>
    private let working: Set<Key>

    public static let none = FinishedTurns(finished: [], working: [])

    public var count: Int { finished.count }

    private init(finished: Set<Key>, working: Set<Key>) {
        self.finished = finished
        self.working = working
    }

    /// - Parameter seen: the card is open, so whatever ended, the user sees it.
    public func next(_ sessions: [ActiveSession], seen: Bool) -> FinishedTurns {
        let ended = seen ? [] : finished.union(working).intersection(Self.keys(sessions, .idle))
        return FinishedTurns(finished: ended, working: Self.keys(sessions, .busy))
    }

    private static func keys(_ sessions: [ActiveSession], _ status: SessionStatus) -> Set<Key> {
        Set(sessions.filter { $0.status == status }.map { Key(machine: $0.machineId, pid: $0.pid) })
    }
}
