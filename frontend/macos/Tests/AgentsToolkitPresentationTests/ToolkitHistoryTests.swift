import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The toolkit's history on the Toolkit page and in its sheets (docs/toolkit-history/PLAN.md; the Windows client's
/// ToolkitHistoryTests).
@MainActor
struct ToolkitHistoryTests {
    private static let newest = "20261218-101500-000-000"
    private static let older = "20261217-090000-000-000"

    private static let edit = ToolkitHistoryRecordInfo(
        id: newest, time: Date(timeIntervalSince1970: 1_797_588_900), cause: .pass,
        entries: [ToolkitHistoryEntryInfo(kind: .skills, name: "review", change: .changed, origins: ["local/main"]),
                  ToolkitHistoryEntryInfo(kind: .rules, name: "style", change: .added, origins: ["local/gone"])],
        folders: [ToolkitHistoryFolder(id: "local/gone", subscription: "Old work")])

    private static let merge = ToolkitHistoryRecordInfo(
        id: older, time: Date(timeIntervalSince1970: 1_797_498_000), cause: .merge,
        entries: [ToolkitHistoryEntryInfo(kind: .skills, name: "review", change: .added)])

    private static let editChange = ToolkitChangeInfo(record: edit, entries: [
        ToolkitEntryChangeInfo(kind: .skills, name: "review", change: .changed, texts: [
            ToolkitTextDiff(kind: .file, name: "SKILL.md", change: .changed, hunks: [
                ToolkitDiffHunk(oldStart: 1, newStart: 1, lines: [ToolkitDiffLine(kind: .context, text: "Read the diff."),
                                                                   ToolkitDiffLine(kind: .removed, text: "Once."),
                                                                   ToolkitDiffLine(kind: .added, text: "Twice.")]),
                ToolkitDiffHunk(oldStart: 20, newStart: 20, lines: [ToolkitDiffLine(kind: .added, text: "The end.")]),
            ]),
            ToolkitTextDiff(kind: .file, name: "tool.bin", change: .added, binary: true, newSize: 5),
        ], canRestore: true, inUndo: true),
        ToolkitEntryChangeInfo(kind: .rules, name: "style", change: .added, canRestore: true),
    ], canUndo: true)

    private let actions = FakeToolkitActions()
    private let texts = Texts.english
    private let sheets = SheetBox()

    @Test func thePageReadsTheNewestChangesOncePerNewestChange() async {
        actions.pages = [ToolkitHistoryPageInfo(records: [Self.edit, Self.merge])]
        let page = page()

        page.show(ToolkitInfo(enabled: true, lastChange: Self.newest))
        await settle { page.historyRead }
        page.show(ToolkitInfo(enabled: true, busy: true, lastChange: Self.newest))
        page.show(ToolkitInfo(enabled: true, lastChange: "20261218-110000-000-000"))
        await settle { actions.historyAsked.count == 2 && page.historyRows.isEmpty }

        #expect(actions.historyAsked.count == 2)
        #expect(actions.historyAsked.allSatisfy { $0.before == nil && $0.limit == ToolkitModel.historyShown && $0.key == nil })
        #expect(page.showsHistoryEmpty)
    }

    @Test func aPageRowWordsItsChangeAndOpensItInTheSheet() async {
        actions.pages = [ToolkitHistoryPageInfo(records: [Self.edit, Self.merge])]
        let page = page()
        page.show(ToolkitInfo(enabled: true, lastChange: Self.newest))
        await settle { page.hasHistory }
        let row = page.historyRows[0]
        actions.pages = [ToolkitHistoryPageInfo(records: [Self.edit, Self.merge])]
        actions.changes[Self.older] = ToolkitChangeInfo(record: Self.merge, entries: [])

        page.openHistory(page.historyRows[1].recordId)
        let sheet = sheets.opened.first as? ToolkitHistorySheet
        await settle { sheet?.records.last?.isSelected == true }

        #expect(row.title == "\(texts.toolkitCausePass) · \(Texts.format(texts.toolkitHistoryFrom, "[local/main], Old work"))")
        #expect(row.entries == "skill review — \(texts.toolkitHistoryChanged) · rule style — \(texts.toolkitHistoryAdded)")
        #expect(row.id == "toolkit-history-row:\(Self.newest)")
        #expect(sheet?.records.last?.id == "toolkit-change:\(Self.older)")
        #expect(sheet?.entries.isEmpty == true)
    }

    @Test func theSheetOpensTheNewestChangeWithItsFirstEntrysDiffAndWhatAnUndoDoes() async {
        let sheet = sheet()

        await sheet.start()

        #expect(actions.historyAsked.count == 1)
        #expect(actions.historyAsked[0].limit == ToolkitHistorySheet.pageSize)
        #expect(sheet.records[0].isSelected)
        #expect(sheet.entries.map(\.key) == ["skills/review", "rules/style"])
        #expect(sheet.lines.map(\.text) == [
            "SKILL.md — \(texts.toolkitHistoryChanged)", "  Read the diff.", "− Once.", "+ Twice.", "⋯", "+ The end.",
            "tool.bin — \(texts.toolkitHistoryAdded)", Texts.format(texts.toolkitDiffBinary, "—", "5"),
        ])
        #expect(sheet.lines[3].isAdded && sheet.lines[2].isRemoved && sheet.lines[0].isHeader)
        #expect(sheet.undoText == Texts.format(texts.toolkitHistoryUndoTakes, "skill review") + "\n"
            + Texts.format(texts.toolkitHistoryUndoLeaves, "rule style"))
        #expect(sheet.canPrimary)
        #expect(sheet.primaryText == texts.toolkitHistoryUndo)
        #expect(sheet.canRestore)
        #expect(!sheet.hasMore)
    }

    @Test func restorePutsTheChosenEntryBackAndTheSameChangeStaysOpen() async {
        let sheet = sheet()
        await sheet.start()
        sheet.chooseEntry("rules/style")
        actions.pages = [ToolkitHistoryPageInfo(records: [Self.edit, Self.merge])]

        sheet.restore()
        await settle { sheet.note != nil && actions.historyAsked.count == 2 && sheet.busyText == nil }

        #expect(actions.restored.map(\.id) == [Self.newest])
        #expect(actions.restored.map(\.key) == ["rules/style"])
        #expect(sheet.note == texts.toolkitHistoryRestored)
        #expect(sheet.records[0].isSelected)
        #expect(sheet.lines.isEmpty)
    }

    @Test func undoSaysWhatItLeftAsItIs() async {
        actions.undoLeft = ["rules/style"]
        let sheet = sheet()
        await sheet.start()

        sheet.primary()
        await settle { sheet.note != nil }

        #expect(actions.undone == [Self.newest])
        #expect(sheet.note == Texts.format(texts.toolkitHistoryUndoneLeft, "rule style"))
    }

    @Test func onlyThisEntryNarrowsTheListAndAllEntriesWidensItAgain() async {
        let sheet = sheet()
        await sheet.start()
        actions.pages = [ToolkitHistoryPageInfo(records: [Self.edit, Self.merge]),
                         ToolkitHistoryPageInfo(records: [Self.edit, Self.merge])]

        sheet.narrow("skills/review")
        await settle { actions.historyAsked.count == 2 && sheet.busyText == nil }
        let narrowed = (sheet.hasFilter, sheet.filterText, sheet.canNarrow)
        sheet.narrow(nil)
        await settle { actions.historyAsked.count == 3 && sheet.busyText == nil }

        #expect(actions.historyAsked[1].key == "skills/review")
        #expect(narrowed.0 && narrowed.1 == Texts.format(texts.toolkitHistoryFilter, "skill review") && !narrowed.2)
        #expect(actions.historyAsked[2].key == nil)
        #expect(!sheet.hasFilter)
    }

    @Test func clearHistoryAsksInASheetThenThePageShowsTheNewStart() async {
        let page = page()
        page.show(ToolkitInfo(enabled: true))
        await settle { page.historyRead }

        page.openClear()
        let clear = sheets.opened.first as? ToolkitClearSheet
        var closed = false
        clear?.onClose = { closed = true }
        clear?.primary()
        await settle { closed && actions.historyAsked.count == 2 }

        #expect(actions.clears == 1)
        #expect(clear?.primaryId == "toolkit-clear-history")
        #expect(actions.historyAsked.count == 2)
    }

    @Test(arguments: [(ToolkitTextKind.native, "claude-rule", "Claude"), (.hiddenNative, "codex-server", "Codex"),
                      (.native, "agy-agent", "Antigravity")])
    func anAgentsOwnTextIsNamedAfterItsAgent(kind: ToolkitTextKind, format: String, agent: String) {
        #expect(texts.toolkitPart(ToolkitTextDiff(kind: kind, name: format, change: .changed)).contains(agent))
    }

    private func page() -> ToolkitModel {
        let page = ToolkitModel(actions: actions, texts: .english)
        page.folderName = { $0 == "local/main" ? "[local/main]" : $0 }
        let sheets = sheets
        page.openSheet = { sheets.opened.append($0) }
        return page
    }

    private func sheet() -> ToolkitHistorySheet {
        actions.pages = [ToolkitHistoryPageInfo(records: [Self.edit, Self.merge])]
        actions.changes[Self.newest] = Self.editChange
        actions.changes[Self.older] = ToolkitChangeInfo(record: Self.merge, entries: [])
        return ToolkitHistorySheet(model: page())
    }

    private func settle(_ condition: @MainActor () -> Bool) async {
        for _ in 0..<200 where !condition() {
            try? await Task.sleep(for: .milliseconds(10))
        }
    }
}
