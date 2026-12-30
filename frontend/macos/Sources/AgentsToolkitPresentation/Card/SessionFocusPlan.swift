import AgentsToolkitProtocol

/// What a click on a running session's line does (the WinUI client's AgentActions.FocusAsync). A server's session that
/// no terminal here shows gets one attached again (`sessions.attach`, answered as a launch). Any other session asks the
/// backend first (`sessions.focus`): a runner that selects its terminal itself handles it; otherwise this computer's
/// session is looked for here by its own process, a server's by the local process the backend names (the local runner
/// whose terminal shows it), and a server's session that no terminal here shows is left alone.
public enum SessionFocusPlan {
    /// The first step of a click.
    public enum Step: Sendable, Equatable {
        /// `sessions.attach`: its outcome told as a launch's, a started one waited on like a launch.
        case attach
        /// `sessions.focus`, then `after(_:row:)`.
        case askBackend
    }

    /// What follows the backend's answer to `sessions.focus`.
    public enum FollowUp: Sendable, Equatable {
        /// The backend brought the terminal forward (the session's runner).
        case done
        /// The terminal of this process here is brought forward (its tty's tab); not finding it is told.
        case findTerminal(pid: Int)
        /// A server's session that no terminal here shows: nothing to bring forward.
        case nothing
    }

    public static func first(_ row: SessionRow) -> Step {
        !row.isLocal && row.detached ? .attach : .askBackend
    }

    /// - Parameter outcome: the backend's answer to `sessions.focus`; nil when it could not be asked.
    public static func after(_ outcome: SessionFocusOutcome?, row: SessionRow) -> FollowUp {
        if outcome?.handled == true { return .done }
        if row.isLocal { return .findTerminal(pid: row.pid) }
        return outcome?.localPid.map { .findTerminal(pid: $0) } ?? .nothing
    }
}
