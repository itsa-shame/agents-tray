import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// What the app follows of an agent's launch answered as started.
struct StartedLaunchTests {
    @Test func aStartedLaunchGivesTheIdTheCardWaitsOn() {
        let started = StartedLaunch.of(.started(.init(launchId: "ab")), .english)

        #expect(started?.launchId == "ab")
        #expect(started?.restartText == nil)
    }

    @Test func anIdeWithoutItsNewPluginIsToldToRestartWhileTheLaunchWaits() {
        let started = StartedLaunch.of(.started(.init(launchId: "ab", restartIde: "WebStorm 2026.3")), .english)

        #expect(started?.launchId == "ab")
        #expect(started?.restartText == "Restart WebStorm 2026.3 so that it loads the Agents Tray plugin installed just "
            + "now. The agent opens in it once WebStorm 2026.3 is back.")
        #expect(StartedLaunch.of(.started(.init(restartIde: "Rider")), .russian)?.restartText?
            .hasPrefix("Перезапустите Rider, чтобы он загрузил") == true)
    }

    @Test func anotherOutcomeIsNoStartedLaunch() {
        #expect(StartedLaunch.of(.failed(.init(error: "no terminal")), .english) == nil)
    }
}
