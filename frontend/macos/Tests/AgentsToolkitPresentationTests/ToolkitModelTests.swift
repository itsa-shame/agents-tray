import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Settings › Agents › Shared toolkit and its sheet (the Windows client's ToolkitViewModelTests and
/// ToolkitMergeSheetViewModelTests).
@MainActor
struct ToolkitModelTests {
    private static let build = "build-box"

    private static let on = ToolkitInfo(
        enabled: true,
        counts: [ToolkitCount(kind: .skills, count: 4), ToolkitCount(kind: .servers, count: 2)],
        folders: [ToolkitFolderInfo(folder: "local/main", accountId: "main"),
                  ToolkitFolderInfo(folder: "local/work", accountId: "work", failed: 2),
                  ToolkitFolderInfo(folder: "\(build)/main", machineId: build, accountId: "main",
                                    unread: "not connected")],
        lastPass: Date(timeIntervalSince1970: 1_794_917_000))

    private static let review = ToolkitConflictInfo(
        id: "skills/review",
        variants: [ToolkitVariantInfo(id: "a", folders: ["local/main"], text: "Review the diff."),
                   ToolkitVariantInfo(id: "b", folders: ["local/work", "\(build)/main"], text: "Review every file."),
                   ToolkitVariantInfo(id: "gone", folders: ["local/spare"], kind: .removed)],
        kind: .skills, name: "review")

    private static let lost = ToolkitConflictInfo(
        id: "removed:local/work",
        variants: [ToolkitVariantInfo(id: "remove", folders: ["local/work"], kind: .removed),
                   ToolkitVariantInfo(id: "restore", folders: [], kind: .restore)],
        removedIn: "local/work", keys: ["skills/a", "skills/b", "rules/c"])

    private static let changes = ToolkitPreviewInfo(changes: [ToolkitFolderChanges(folder: "local/work", changes: [
        ToolkitChange(kind: .skills, name: "review", change: .replaced),
        ToolkitChange(kind: .servers, name: "files", change: .added, notHere: .otherOs),
        ToolkitChange(kind: .agents, name: "planner", change: .added, notes: [ToolkitNote(kind: .shellInjection)])
    ])])

    private let actions = FakeToolkitActions()
    private let texts = Texts.english
    /// The sheets the page opened, in order.
    private let sheets = SheetBox()

    private func page() -> ToolkitModel {
        let page = ToolkitModel(actions: actions, texts: .english)
        page.folderName = { "[\($0)]" }
        let sheets = sheets
        page.openSheet = { sheets.opened.append($0) }
        return page
    }

    private static func account(_ id: String, machine: String? = nil, connected: Bool = true) -> AccountRow {
        var row = AccountRow(id: id, name: id, plan: "", isDefault: false, canRemove: true, limits: [], noDataText: nil,
                             updatedText: "")
        row.machineId = machine
        row.sharedToolkit = connected
        return row
    }

    @Test func offShowsTheSwitchAloneAndOnShowsWhatTheToolkitHolds() {
        let page = page()
        #expect(!page.hasInfo)
        #expect(!page.canToggle)

        page.show(ToolkitInfo())
        #expect(page.canToggle)
        #expect(!page.isEnabled)
        #expect(page.lastPassText == texts.toolkitNever)

        page.show(Self.on)
        #expect(page.isEnabled)
        #expect(page.countsText == Texts.format(texts.toolkitCounts, 4, 0, 0, 2))
        #expect(!page.hasConflicts)
    }

    @Test func everySubscriptionHasItsBoxWithWhatTheLastPassFoundOfItsFolder() {
        let page = page()
        page.show(Self.on)
        page.showSubscriptions([Self.account("main"), Self.account("work"), Self.account("main", machine: Self.build),
                                Self.account("spare", connected: false)])

        #expect(page.subscriptions.map(\.id) == ["toolkit-subscription:local/main", "toolkit-subscription:local/work",
                                                 "toolkit-subscription:\(Self.build)/main",
                                                 "toolkit-subscription:local/spare"])
        #expect(page.subscriptions.map(\.text) == ["[local/main]", "[local/work]", "[\(Self.build)/main]",
                                                   "[local/spare]"])
        #expect(page.subscriptions.map(\.isChecked) == [true, true, true, false])
        #expect(page.subscriptions[1].note == Texts.format(texts.toolkitFailed, 2))
        #expect(page.subscriptions[2].note == Texts.format(texts.toolkitUnread, "not connected"))

        // A server that follows another computer's toolkit says so on each of its subscriptions.
        page.show(ToolkitInfo(enabled: true, folders: Self.on.folders, foreign: [Self.build]))
        #expect(page.subscriptions[2].note == texts.toolkitForeign)
        #expect(page.subscriptions[0].note == nil)
    }

    @Test func turningItOnOpensTheFirstMergeAndTurningItOffSavesAtOnce() async {
        let page = page()
        page.show(ToolkitInfo())
        actions.previews = [ToolkitPreviewInfo()]

        await page.toggle()
        await settle { !actions.previewed.isEmpty }

        let sheet = sheets.opened.first as? ToolkitMergeSheet
        #expect(sheet?.title == texts.toolkitEnableTitle)
        #expect(actions.previewed.first?.joining == nil)

        page.show(Self.on)
        await page.toggle()
        #expect(actions.disables == 1)
        #expect(!page.isEnabled)
        #expect(sheets.opened.count == 1)
    }

    @Test func aBoxTickedWhileOnOpensThatSubscriptionsMergeAndOtherBoxesSaveAtOnce() async {
        let page = page()
        page.show(Self.on)
        page.showSubscriptions([Self.account("main", machine: Self.build, connected: false), Self.account("work")])
        actions.previews = [ToolkitPreviewInfo()]

        await page.toggle(page.subscriptions[0])
        await settle { !actions.previewed.isEmpty }
        #expect((sheets.opened.first as? ToolkitMergeSheet)?.title == Texts.format(texts.toolkitJoinTitle, "[\(Self.build)/main]"))
        #expect(actions.previewed.first?.machine == Self.build)
        #expect(actions.previewed.first?.joining == "main")

        actions.setError = "the subscription is gone"
        await page.toggle(page.subscriptions[1])
        #expect(actions.sets.count == 1)
        #expect(actions.sets.first?.connected == false)
        #expect(page.error == "the subscription is gone")
    }

    @Test func theFirstMergeWaitsForAChoiceShowsTheChangesThenTurnsItOn() async throws {
        let page = page()
        page.show(ToolkitInfo())
        actions.previews = [ToolkitPreviewInfo(conflicts: [Self.review]), Self.changes]
        await page.toggle()
        let sheet = try #require(sheets.opened.first as? ToolkitMergeSheet)
        await settle { sheet.hasConflicts }

        #expect(sheet.steps.map(\.key) == ["Conflicts", "Changes"])
        #expect(sheet.conflicts.first?.title == "\(texts.toolkitKindSkill) review")
        #expect(sheet.conflicts.first?.variants.map(\.label) == [
            Texts.format(texts.toolkitVariantFrom, "[local/main]"),
            Texts.format(texts.toolkitVariantFrom, "[local/work], [\(Self.build)/main]"),
            texts.toolkitVariantRemoved
        ])
        #expect(!sheet.canPrimary)
        sheet.choose("skills/review", "b")
        #expect(sheet.conflicts.first?.chosenText == "Review every file.")
        #expect(sheet.canPrimary)

        sheet.primary()
        await settle { sheet.isChangesStep }
        #expect(actions.previewed.last?.choices == ["skills/review": "b"])
        #expect(sheet.primaryText == texts.toolkitEnableButton)
        #expect(sheet.changesText.components(separatedBy: "\n") == [
            "[local/work]",
            "    \(texts.toolkitChangeReplaced) · \(texts.toolkitKindSkill) review",
            "    \(texts.toolkitChangeAdded) · \(texts.toolkitKindServer) files — \(texts.toolkitNotHereOtherOs)",
            "    \(texts.toolkitChangeAdded) · \(texts.toolkitKindAgent) planner",
            "        " + texts.toolkitNoteShellInjection
        ])

        var closed = false
        sheet.onClose = { closed = true }
        sheet.primary()
        await settle { closed }
        #expect(actions.enabled == [["skills/review": "b"]])
        #expect(page.isEnabled)
    }

    @Test func foldersThatChangedMeanwhileBringTheSheetBackToTheOpenConflicts() async throws {
        let page = page()
        page.show(ToolkitInfo())
        actions.previews = [ToolkitPreviewInfo(), ToolkitPreviewInfo(conflicts: [Self.lost])]
        await page.toggle()
        let sheet = try #require(sheets.opened.first as? ToolkitMergeSheet)
        await settle { sheet.showsNoConflicts }
        #expect(sheet.canPrimary)

        sheet.primary()
        await settle { sheet.hasConflicts }
        #expect(sheet.isConflictsStep)
        #expect(sheet.error == texts.toolkitConflictsChanged)
        #expect(sheet.conflicts.first?.title == Texts.format(texts.toolkitMassRemoval, "[local/work]", 3))
        #expect(sheet.conflicts.first?.variants.map(\.label) == [
            texts.toolkitVariantRemoveAll, Texts.format(texts.toolkitVariantRestore, "[local/work]")
        ])
    }

    @Test func resolvingTakesTheOpenConflictsHasNoStepsAndAppliesTheChoices() async throws {
        let page = page()
        page.show(ToolkitInfo(enabled: true, conflicts: [Self.review, Self.lost]))
        #expect(page.hasConflicts)
        #expect(page.conflictsText.components(separatedBy: "\n").first == "\(texts.toolkitKindSkill) review")

        page.openResolve()
        let sheet = try #require(sheets.opened.first as? ToolkitMergeSheet)
        #expect(sheet.steps.isEmpty)
        #expect(sheet.title == texts.toolkitResolveTitle)
        #expect(sheet.primaryText == texts.toolkitApplyButton)
        sheet.choose("skills/review", "gone")
        #expect(!sheet.canPrimary)
        sheet.choose("removed:local/work", "remove")
        var closed = false
        sheet.onClose = { closed = true }
        sheet.primary()
        await settle { closed }

        #expect(actions.resolved == [["skills/review": "gone", "removed:local/work": "remove"]])
        #expect(actions.previewed.isEmpty)
        #expect(!page.hasConflicts)
    }

    @Test func aRefusedReadShowsTheBackendsWords() async {
        let page = page()
        actions.info = nil

        await page.read()

        #expect(page.error?.hasSuffix("the toolkit cannot be read") == true)
        #expect(!page.hasInfo)
    }

    private func settle(_ condition: @MainActor () -> Bool) async {
        for _ in 0..<200 where !condition() {
            try? await Task.sleep(for: .milliseconds(10))
        }
    }
}

/// The sheets a page opened (a class, so the page's closure can add to it).
@MainActor
final class SheetBox {
    var opened: [any SettingsSheet] = []
}
