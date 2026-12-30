import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The launches "New agent" waits on until their agent opens.
struct PendingLaunchesTests {
    private let start = Date(timeIntervalSince1970: 1_800_000_000)
    private let first = "0123456789abcdef0123456789abcdef"
    private let second = "fedcba9876543210fedcba9876543210"

    @Test func nothingIsWaitedOnAtFirst() {
        #expect(PendingLaunches.none.isEmpty)
        #expect(PendingLaunches.none.nextExpiry == nil)
    }

    @Test func aStartedLaunchIsWaitedOnUntilItSettles() {
        let started = PendingLaunches.none.started(first, at: start)

        #expect(!started.isEmpty)
        #expect(started.ids == [first])
        #expect(started.settled(first, at: start + 5).isEmpty)
    }

    @Test func theButtonStaysBusyUntilEveryLaunchHasSettled() {
        let both = PendingLaunches.none.started(first, at: start).started(second, at: start + 1)
        let one = both.settled(first, at: start + 2)

        #expect(one.ids == [second])
        #expect(one.settled("someone-else", at: start + 3).ids == [second])
        #expect(one.settled(second, at: start + 4).isEmpty)
    }

    @Test func aSettlementBeforeItsAnswerKeepsTheLateAnswerFromWaiting() {
        let early = PendingLaunches.none.settled(first, at: start)

        #expect(early.isEmpty)
        let answered = early.started(first, at: start + 0.2)
        #expect(answered.isEmpty)
        #expect(answered.started(second, at: start + 1).ids == [second])
    }

    @Test func anEarlySettlementIsForgottenAfterFourMinutes() {
        let early = PendingLaunches.none.settled(first, at: start)

        #expect(early.started(first, at: start + PendingLaunches.maxAge - 1).isEmpty)
        #expect(early.started(first, at: start + PendingLaunches.maxAge).ids == [first])
    }

    @Test func aLaunchThatNeverSettlesIsDroppedAfterFourMinutes() {
        let started = PendingLaunches.none.started(first, at: start).started(second, at: start + 60)

        #expect(started.nextExpiry == start + PendingLaunches.maxAge)
        #expect(started.pruned(now: start + PendingLaunches.maxAge - 1).ids == [first, second])
        let pruned = started.pruned(now: start + PendingLaunches.maxAge)
        #expect(pruned.ids == [second])
        #expect(pruned.nextExpiry == start + 60 + PendingLaunches.maxAge)
        #expect(pruned.pruned(now: start + 60 + PendingLaunches.maxAge).isEmpty)
    }

    @Test func aRepeatedAnswerKeepsTheFirstTime() {
        let started = PendingLaunches.none.started(first, at: start).started(first, at: start + 100)

        #expect(started.nextExpiry == start + PendingLaunches.maxAge)
    }
}
