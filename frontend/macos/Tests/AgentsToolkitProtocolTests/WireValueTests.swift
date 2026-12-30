import Foundation
import Testing

@testable import AgentsToolkitProtocol

struct WireDateTests {
    @Test(arguments: [
        ("2026-11-17T11:53:20+00:00", 1_794_916_400.0),
        ("2026-11-17T11:53:20Z", 1_794_916_400.0),
        ("2026-11-17T14:53:20+03:00", 1_794_916_400.0),
        ("2026-11-17T06:53:20-0500", 1_794_916_400.0),
        ("2026-11-17T11:53:20", 1_794_916_400.0),
        ("2026-11-17T11:53:20.5Z", 1_794_916_400.5),
        ("2026-11-17T11:53:20.1234567+00:00", 1_794_916_400.1234567)
    ])
    func dotNetDatesRead(text: String, seconds: Double) throws {
        let date = try #require(WireDate.parse(text))
        #expect(abs(date.timeIntervalSince1970 - seconds) < 0.000_000_5)
    }

    @Test(arguments: ["", "2026-11-17", "2026-11-17T11:53", "2026-11-17T11:53:20+3", "x026-11-17T11:53:20Z"])
    func anythingElseDoesNot(text: String) {
        #expect(WireDate.parse(text) == nil)
    }

    /// A Date near 2026 holds about a quarter of a microsecond, so the fraction here is one a Double spells exactly.
    @Test func aDateWritesInUtcAndReadsBack() throws {
        let date = Date(timeIntervalSince1970: 1_794_916_400.25)
        let text = WireDate.format(date)

        #expect(text == "2026-11-17T11:53:20.2500000Z")
        #expect(WireDate.parse(text) == date)
        #expect(WireDate.format(Date(timeIntervalSince1970: 1_794_916_400)) == "2026-11-17T11:53:20Z")
    }
}

struct TimeSpanTests {
    @Test(arguments: [
        ("00:00:30", 30.0),
        ("01:02:03", 3_723.0),
        ("1.02:03:04.5000000", 93_784.5),
        ("-00:01:00", -60.0)
    ])
    func theConstantFormatReadsAndWritesBack(text: String, seconds: Double) {
        #expect(TimeSpan.parse(text) == seconds)
        #expect(TimeSpan.format(seconds) == text)
    }

    @Test func somethingElseIsNotATimeSpan() {
        #expect(TimeSpan.parse("30") == nil)
        #expect(TimeSpan.parse("a:b:c") == nil)
    }
}

struct WireFlagsTests {
    private let names: [(name: String, value: Int)] = [("none", 0), ("win", 1), ("ctrl", 2), ("alt", 4)]

    @Test func namesFollowEnumToString() {
        #expect(WireFlagsCoding.text(of: 0, names: names) == "none")
        #expect(WireFlagsCoding.text(of: 5, names: names) == "win, alt")
        #expect(WireFlagsCoding.text(of: 2, names: names) == "ctrl")
        #expect(WireFlagsCoding.text(of: 9, names: names) == "9")
    }
}
