import Foundation

/// The agents' launches answered as started whose agent has not opened yet: the card's "New agent" button looks busy
/// while there is any. `launch.settled` ends a launch. A settlement can come before the launch's own answer (the runner
/// attached before the backend watched the launch), so one for a launch not waited on is remembered and the late
/// answer adds nothing. Both are dropped after `maxAge`, past the backend's longest wait (3½ minutes for an IDE).
public struct PendingLaunches: Sendable, Equatable {
    /// How long a launch, or a settlement that came first, is kept at most.
    public static let maxAge: TimeInterval = 4 * 60

    public static let none = PendingLaunches(waiting: [:], early: [:])

    /// The launches waited on, by id, with when they were answered.
    private let waiting: [String: Date]
    /// Settlements of launches not waited on (yet), by id, with when they came.
    private let early: [String: Date]

    public var isEmpty: Bool { waiting.isEmpty }

    /// The launches waited on.
    public var ids: Set<String> { Set(waiting.keys) }

    /// When the oldest launch waited on is dropped, the time to look again; nil when nothing is waited on.
    public var nextExpiry: Date? { waiting.values.min().map { $0.addingTimeInterval(Self.maxAge) } }

    private init(waiting: [String: Date], early: [String: Date]) {
        self.waiting = waiting
        self.early = early
    }

    /// A launch answered as started at `now` (its `launchId`): waited on, unless its settlement came first.
    public func started(_ id: String, at now: Date) -> PendingLaunches {
        let kept = pruned(now: now)
        guard kept.early[id] == nil else {
            return PendingLaunches(waiting: kept.waiting, early: kept.early.filter { $0.key != id })
        }
        return PendingLaunches(waiting: kept.waiting.merging([id: now]) { first, _ in first }, early: kept.early)
    }

    /// `launch.settled` at `now`: the launch is no longer waited on; one not waited on yet is remembered for its answer.
    public func settled(_ id: String, at now: Date) -> PendingLaunches {
        let kept = pruned(now: now)
        guard kept.waiting[id] == nil else {
            return PendingLaunches(waiting: kept.waiting.filter { $0.key != id }, early: kept.early)
        }
        return PendingLaunches(waiting: kept.waiting, early: kept.early.merging([id: now]) { _, latest in latest })
    }

    /// Without what is `maxAge` old or older at `now`.
    /// Every launch waited on given up (the card's cancel); the ones that settled first are still remembered.
    public func cancelled() -> PendingLaunches {
        PendingLaunches(waiting: [:], early: early)
    }

    public func pruned(now: Date) -> PendingLaunches {
        let isFresh: (Date) -> Bool = { now.timeIntervalSince($0) < Self.maxAge }
        return PendingLaunches(waiting: waiting.filter { isFresh($0.value) }, early: early.filter { isFresh($0.value) })
    }
}
