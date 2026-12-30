import Testing

@testable import AgentsToolkitPresentation

/// The Markdown agents write, read into blocks (the Windows client's MarkdownTests, the same cases).
struct MarkdownTests {
    private func blocks(_ text: String) -> [String] {
        Markdown.parse(text).map { "\($0.kind) \($0.level) \($0.marker) \($0.text)" }
    }

    @Test func blocksAreReadByTheirMarks() {
        let text = "## Порты\r\none\r\ntwo\r\n\r\n- a\r\n  goes on\r\n  - b\r\n1. c\r\n- [x] done\r\n\r\n> said\r\n\r\n---\r\nend"
        #expect(blocks(text) == [
            "heading 2  Порты", "paragraph 0  one two", "listItem 0 • a goes on", "listItem 1 • b", "listItem 0 1. c",
            "listItem 0 ☑ done", "quote 0  said", "rule 0  ", "paragraph 0  end",
        ])
    }

    @Test func codeKeepsItsLinesAndMarksAndAnOpenFenceHoldsTheRest() {
        #expect(blocks("```sh\n# not a heading\n  **x**\n```\nafter")
            == ["code 0  # not a heading\n  **x**", "paragraph 0  after"])
        #expect(blocks("```\na\nb") == ["code 0  a\nb"])
    }

    @Test func aTableLinesItsColumnsUp() {
        let table = Markdown.parse("| Name | Port |\n|---|:-:|\n| site | `8080` |\n| a | 1 |")
        #expect(table.map(\.text) == ["Name  Port\n────  ────\nsite  8080\na     1"])
    }

    @Test func aLinesLookIsReadAndNamesWithUnderscoresStay() {
        #expect(Markdown.inlines("**Why:** the `a_b **c**` of snake_case_name, 2 * 3 * 4, *slanted* [[other-page]]") == [
            .init("Why:", isBold: true), .init(" the "), .init("a_b **c**", isCode: true),
            .init(" of snake_case_name, 2 * 3 * 4, "), .init("slanted", isItalic: true), .init(" "),
            .init("other-page", isItalic: true),
        ])
        #expect(Markdown.inlines("**_both_**") == [.init("both", isBold: true, isItalic: true)])
    }

    @Test func onlyWebAddressesLeadAnywhereAndHtmlIsText() {
        #expect(Markdown.inlines("[docs](https://example.com/a) [file](file:///C:/x.exe) https://example.com/b.") == [
            .init("docs", url: "https://example.com/a"), .init(" "), .init("file"), .init(" "),
            .init("https://example.com/b", url: "https://example.com/b"), .init("."),
        ])
        #expect(Markdown.parse("<script>x</script>").map(\.text) == ["<script>x</script>"])
    }
}
