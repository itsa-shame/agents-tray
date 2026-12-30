import Foundation

/// When the tray scans the sessions again: 10 s after a scan, 3 s while an agent works or waits for the user (the icon
/// shows a question soon after it was asked), 2 s while the card is open (then in detail), and at once when the card opens
/// or the backend's state changed. A server's scan answer that brings news (its first one on a link,
/// a change in its agents, sign-ins or plan) raises `state.changed`: the next scan shows that server's agents and
/// subscriptions without waiting for the timer, as the Windows and Linux clients do.
public struct ScanTimer: Sendable, Equatable {
    public static let every: Duration = .seconds(10)
    public static let everyWhileActive: Duration = .seconds(3)
    public static let everyWhileOpen: Duration = .seconds(2)

    /// When the next timed scan is due; nil before the first scan (it is due at once).
    public private(set) var next: ContinuousClock.Instant?
    /// Something asked for a scan before the timer is up.
    public private(set) var isWoken = false

    public init() {}

    /// The pause after a scan.
    public static func pause(cardOpen: Bool, active: Bool = false) -> Duration {
        cardOpen ? everyWhileOpen : active ? everyWhileActive : every
    }

    /// Whether the scan is due now.
    public func isDue(at now: ContinuousClock.Instant) -> Bool {
        guard let next else { return true }
        return isWoken || now >= next
    }

    /// A scan starts: it answers every wake-up that came before it.
    public mutating func starting() {
        isWoken = false
    }

    /// A scan has ended: the next one comes after the pause, or at once when a wake-up came while it ran (its answer
    /// may predate what woke it).
    /// - Parameter active: an agent works or waits for the user.
    public mutating func scanned(at now: ContinuousClock.Instant, cardOpen: Bool, active: Bool = false) {
        next = now + Self.pause(cardOpen: cardOpen, active: active)
    }

    /// The card opened, or the backend's state changed: scan at once.
    public mutating func wake() {
        isWoken = true
    }
}
