import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A mapping in words, its patterns, the review before a first copy and a mapping's details (the Windows client's
/// FolderViewModelsTests).
@MainActor
struct FolderModelsTests {
    private static let conflict = MachineSamples.conflict

    @Test func aMappingIsWordedByItsPauseThenProblemsThenConflictsThenActivity() {
        let problem = FolderProblem(kind: .history, detail: "")
        let diverged = FolderProblem(kind: .diverged, detail: "", ref: "refs/heads/main")

        #expect(FolderStates.status(MachineSamples.folder(.paused, problems: [problem]), .english)
            == FolderStatus("paused: the server is unreachable", .caution))
        #expect(FolderStates.status(MachineSamples.folder(.inStep, conflicts: [Self.conflict], problems: [problem]),
                                    .english) == FolderStatus("problem", .critical))
        #expect(FolderStates.status(MachineSamples.folder(.inStep, conflicts: [Self.conflict, Self.conflict,
                                                                                Self.conflict]), .russian)
            == FolderStatus("3 конфликта", .critical))
        #expect(FolderStates.status(MachineSamples.folder(.inStep, conflicts: [Self.conflict], problems: [diverged]),
                                    .english) == FolderStatus("2 conflicts", .critical))
        #expect(FolderStates.status(MachineSamples.folder(.inStep), .english) == FolderStatus("in step", .normal))
        #expect(FolderStates.status(MachineSamples.folder(.preparing, preparing: .history), .english)
            == FolderStatus("sending the history", .busy))
    }

    @Test func aPassesProgressReadsAsFilesAndSizesAndAsAFraction() throws {
        let progress = FolderProgress(files: 120, bytes: 3_400_000, totalFiles: 300, totalBytes: 12_000_000)

        #expect(FolderStates.status(MachineSamples.folder(.firstPass, progress: progress), .english).text
            == "copying: files: 120 of 300 · 3.4 MB of 12 MB")
        #expect(abs(try #require(FolderStates.percent(progress)) - 28.33) < 0.01)
        #expect(FolderStates.percent(FolderProgress(files: 120, bytes: 0, totalFiles: 300)) == 40)
        #expect(FolderStates.percent(FolderProgress(files: 120, bytes: 0)) == nil)
        #expect(FolderStates.progress(FolderProgress(files: 120, bytes: 0), .english) == "files: 120")
        #expect(FolderStates.preparingText(MachineSamples.folder(.preparing,
                                                                 progress: FolderProgress(files: 0, bytes: 12_500_000,
                                                                                          totalBytes: 97_000_000),
                                                                 preparing: .download), .russian)
            == "загрузка Mutagen: 12,5 МБ из 97 МБ")
    }

    @Test func ownPatternsReadOneALineAndTheFirstThatDoesNotReadIsNamed() {
        let patterns = IgnoreLines.patterns(" .env \n\n*.log\r\n.env\n!keep.log")

        #expect(patterns == [".env", "*.log", "!keep.log"])
        #expect(IgnoreLines.firstInvalid(patterns) == nil)
        #expect(IgnoreLines.firstInvalid(["ok", "[unclosed", "!"]) == "[unclosed")
        #expect(IgnoreLines.text([".env", "*.log"]) == ".env\n*.log")
    }

    @Test(arguments: ["!", "/", "./", "[a", "{a,b", "a\tb", ""])
    func aPatternMutagenWouldRefuseIsRefusedHere(pattern: String) {
        #expect(!FolderIgnores.isValid(pattern))
    }

    @Test(arguments: [".env", "build/", "/dist", "!keep.log", "**/*.tmp", "\\[literal", "[ab]*", "{a,b}.txt"])
    func aPatternThatReadsIsTaken(pattern: String) {
        #expect(FolderIgnores.isValid(pattern))
    }

    @Test func theReviewRecommendsLfUnlessUncommittedChangesRefuseIt() {
        let review = FolderReview(machineId: "build-box", localFolder: "/Users/user/Projects/site", repository: true,
                                  crlf: CrlfFacts(files: 412, uncommitted: false))
        let blocked = FolderReview(machineId: "build-box", localFolder: "/Users/user/Projects/site", repository: true,
                                   crlf: CrlfFacts(files: 412, uncommitted: true))

        let recommended = FolderReviewModel(review: review, machineName: "build box", forLaunch: true, texts: .english)
        let refused = FolderReviewModel(review: blocked, machineName: "build box", forLaunch: true, texts: .english)
        refused.chooseLf()

        #expect(recommended.lineEndings == .lf)
        #expect(refused.lineEndings == .crlf)
        #expect(refused.lfBlocked)
        #expect(recommended.confirmText == "Copy and start")
        #expect(recommended.crlfText.contains("412"))
    }

    @Test func theReviewsAnswersCarryTheTypedPatternsAndRefuseOneThatDoesNotRead() {
        let plain = FolderReview(machineId: "build-box", localFolder: "/Users/user/Projects/notes", repository: false,
                                 ignores: FolderIgnores.defaults)
        let review = FolderReviewModel(review: plain, machineName: "build box", forLaunch: false, texts: .english)
        var confirmed: FolderAnswers?
        review.onConfirmed = { confirmed = $0 }

        review.ownPatterns = ".env\n[broken"
        review.confirm()
        #expect(confirmed == nil)
        #expect(review.error == "Not a pattern: [broken")

        review.ownPatterns = ".env\nbuild/"
        #expect(review.error == nil)
        review.confirm()
        #expect(confirmed == FolderAnswers(ignores: [".env", "build/"], lineEndings: LineEndingChoice.none))
        #expect(review.confirmText == "Copy")
    }

    @Test func theReviewSaysWhenItListsOnlyThePathsItHas() {
        let many = (0..<FolderReviewLimits.maxIgnoredNow).map { "out/\($0).o" }
        let review = FolderReview(machineId: "build-box", localFolder: "/Users/user/Projects/site", repository: true,
                                  ignoredNow: many)

        let model = FolderReviewModel(review: review, machineName: "build box", forLaunch: true, texts: .english)

        #expect(model.ignoredNowText.hasSuffix(Texts.format(Texts.english.reviewIgnoredMore, 200)))
        #expect(model.gitRulesText == Texts.english.gitRulesNone)
    }

    @Test func theDetailsListConflictsAndDivergedBranchesAndResolveEachByItsKey() async {
        let actions = FakeFolderActions()
        let details = FolderDetailsModel(actions: actions, texts: .english)
        let diverged = FolderProblem(kind: .diverged, detail: "", ref: "refs/heads/main")
        let halted = FolderProblem(kind: .halted, detail: "root emptied")

        details.show(MachineSamples.folder(.inStep, conflicts: [Self.conflict], problems: [diverged, halted]),
                     texts: .english, now: MachineSamples.now)
        await details.keepServer(details.conflicts[0])
        await details.keepLocal(details.conflicts[1])

        #expect(details.conflicts.map(\.id) == ["conflict:README.md", "diverged:refs/heads/main"])
        #expect(details.conflicts[1].text.hasPrefix("main moved on both sides"))
        #expect(details.problems.map(\.text) == [Texts.english.folderProblemHalted])
        #expect(details.problems.map(\.id) == ["folder-problem:Halted"])
        #expect(actions.resolved == [FolderResolution(keep: .server, path: "README.md"),
                                     FolderResolution(keep: .local, ref: "refs/heads/main")])
    }

    @Test func typedPatternsSurviveAnUpdateAndASaveChecksThemFirst() async {
        let actions = FakeFolderActions()
        let details = FolderDetailsModel(actions: actions, texts: .english)
        let folder = MachineSamples.folder(.inStep, ignores: [".env"])
        details.show(folder, texts: .english, now: MachineSamples.now)

        details.ignores = ".env\n*.tmp"
        details.show(MachineSamples.folder(.syncing, ignores: [".env"]), texts: .english, now: MachineSamples.now)
        #expect(details.ignores == ".env\n*.tmp")
        #expect(details.ignoresChanged)

        details.ignores = "[x"
        await details.saveIgnores()
        #expect(details.ignoresError == "Not a pattern: [x")
        #expect(actions.saved.isEmpty)

        details.ignores = ".env\n*.tmp"
        await details.saveIgnores()
        #expect(actions.saved == [[".env", "*.tmp"]])
    }

    @Test func theFactsNameTheCopyTheLineEndingsAndWhatMovedLast() {
        let details = FolderDetailsModel(actions: FakeFolderActions(), texts: .english)
        let folder = FolderState(machineId: "build-box", localFolder: "/Users/user/Projects/site",
                                 serverFolder: "/home/agents-toolkit/projects/site-1", activity: .inStep, lineEndings: .lf,
                                 repository: true, exchangedAt: MachineSamples.now.addingTimeInterval(-120))

        details.show(folder, texts: .english, now: MachineSamples.now, zone: .gmt)

        #expect(details.serverFolder == "/home/agents-toolkit/projects/site-1")
        #expect(details.lineEndingsText == "switched to LF")
        #expect(details.filesText == "nothing has been synchronized yet")
        #expect(details.historyText == "no branch or tag has moved yet; checked 2m ago")
        #expect(details.hasGitRules)
    }
}
