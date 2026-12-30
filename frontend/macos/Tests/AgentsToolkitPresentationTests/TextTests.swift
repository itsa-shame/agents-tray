import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

struct PluralTests {
    @Test(arguments: [(1, "one"), (2, "few"), (4, "few"), (5, "many"), (11, "many"), (12, "many"), (21, "one"),
                      (22, "few"), (25, "many"), (111, "many")])
    func russianPicksItsThreeForms(count: Int, form: String) {
        #expect(Plural.russian(count, one: "one", few: "few", many: "many") == form)
    }

    @Test func englishHasOneAndMany() {
        #expect(Plural.pick(.en, 1, one: "session", few: "-", many: "sessions") == "session")
        #expect(Plural.pick(.en, 2, one: "session", few: "-", many: "sessions") == "sessions")
    }
}

struct FormattingTests {
    @Test(arguments: [(0, "0"), (999, "999"), (1_000, "1k"), (412_499, "412k"), (412_500, "413k"),
                      (1_000_000, "1M"), (1_234_567, "1.2M"), (1_299_999, "1.2M")])
    func tokensRoundToThousandsAndCutMillions(count: Int, text: String) {
        #expect(Formatting.tokens(count) == text)
    }

    @Test func durationsKeepTwoUnits() {
        let texts = Texts.english
        #expect(Formatting.duration(30, texts) == texts.durationUnderMinute)
        #expect(Formatting.duration(45 * 60, texts) == Texts.format(texts.durationMinutes, 45))
        #expect(Formatting.duration((2 * 60 + 14) * 60, texts)
            == Texts.format(texts.durationHours, 2) + " " + Texts.format(texts.durationMinutes, 14))
        #expect(Formatting.duration(((3 * 24 + 4) * 60 + 5) * 60, texts)
            == Texts.format(texts.durationDays, 3) + " " + Texts.format(texts.durationHours, 4))
        #expect(Formatting.duration(-60, texts) == texts.durationUnderMinute)
    }

    @Test func percentsAreClampedAndRounded() {
        #expect(Formatting.percent(40.5) == "41%")
        #expect(Formatting.percent(120) == "100%")
        #expect(Formatting.percent(-3) == "0%")
    }
}

struct TextsTests {
    @Test func bothLanguagesHaveTheTexts() {
        #expect(Texts.english.newAgent == "New agent")
        #expect(Texts.russian.newAgent != Texts.english.newAgent)
        #expect(Texts.for(.ru).language == .ru)
    }

    @Test func formatsFillTheirPlaces() {
        #expect(Texts.format("{0} of {1}", "412k", "1M") == "412k of 1M")
    }

    @Test func theSummaryNamesOnlyWhatThereIs() {
        let texts = Texts.english
        #expect(texts.sessionSummary(working: 0, idle: 0) == "")
        #expect(texts.sessionSummary(working: 1, idle: 3) == "1 \(texts.workingOne) · 3 \(texts.idleMany)")
    }
}
