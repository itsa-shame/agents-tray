import AgentsTrayProtocol
import Foundation

/// An agent's launch answered as started, as the app follows it: the id the card waits on (`launch.settled`), and the
/// message when the IDE runs without the plugin just installed (the launch waits for its restart, the card stays busy).
public struct StartedLaunch: Sendable, Equatable {
    /// The launch's id; nil when the backend named none.
    public let launchId: String?
    /// "Restart WebStorm so that it loads…"; nil when the IDE needs no restart.
    public let restartText: String?

    /// The launch's answer when it started; nil for any other outcome (told as an error elsewhere).
    public static func of(_ outcome: LaunchOutcome, _ t: Texts) -> StartedLaunch? {
        guard case .started(let started) = outcome else { return nil }
        return StartedLaunch(launchId: started.launchId,
                             restartText: started.restartIde.map { Texts.format(t.restartIdeText, $0) })
    }
}
