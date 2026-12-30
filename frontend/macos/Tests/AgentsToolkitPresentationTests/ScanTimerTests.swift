import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// When the tray scans again: the timer's pause, and at once after a state change (a just-connected server's agents and
/// subscriptions come with the next scan, not the timer's).
struct ScanTimerTests {
    private let start = ContinuousClock.now

    @Test func theFirstScanIsDueAtOnceThenAfterThePause() {
        var timer = ScanTimer()
        #expect(timer.isDue(at: start))

        timer.starting()
        timer.scanned(at: start, cardOpen: false)

        #expect(!timer.isDue(at: start + .seconds(9)))
        #expect(timer.isDue(at: start + .seconds(10)))
    }

    @Test func theCardOpenScansEveryTwoSeconds() {
        var timer = ScanTimer()
        timer.starting()
        timer.scanned(at: start, cardOpen: true)

        #expect(!timer.isDue(at: start + .seconds(1)))
        #expect(timer.isDue(at: start + .seconds(2)))
    }

    @Test func anAgentAtWorkOrWaitingScansEveryThreeSeconds() {
        var timer = ScanTimer()
        timer.starting()
        timer.scanned(at: start, cardOpen: false, active: true)

        #expect(!timer.isDue(at: start + .seconds(2)))
        #expect(timer.isDue(at: start + .seconds(3)))
        #expect(ScanTimer.pause(cardOpen: true, active: true) == .seconds(2))
    }

    @Test func aStateChangeMakesTheScanDueAtOnceAndTheScanUsesItUp() {
        var timer = ScanTimer()
        timer.starting()
        timer.scanned(at: start, cardOpen: false)

        timer.wake()
        #expect(timer.isDue(at: start + .seconds(1)))

        timer.starting()
        timer.scanned(at: start + .seconds(1), cardOpen: false)
        #expect(!timer.isDue(at: start + .seconds(2)))
    }

    @Test func aStateChangeWhileAScanRunsAsksForAnotherScanAfterIt() {
        var timer = ScanTimer()
        timer.starting()
        timer.wake()
        timer.scanned(at: start, cardOpen: false)

        #expect(timer.isDue(at: start + .milliseconds(200)))
    }
}
