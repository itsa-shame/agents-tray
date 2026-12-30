import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A launch on a server in a folder without a copy there: the review answered with its defaults, unattended, then one
/// launch more; "New agent" busy while the call is pending.
struct ServerLaunchTests {
    private static let site = "/home/user/Projects/site"

    @Test func aCrlfTreeIsKeptAsItIsAndTheProposedPatternsAreTaken() {
        let review = FolderReview(machineId: "build-server", localFolder: Self.site, repository: true,
                                  gitIgnores: ["bin/"], ignores: ["node_modules/"], ignoredNow: ["bin/"],
                                  crlf: CrlfFacts(files: 4550, uncommitted: true))

        let answers = ServerLaunch.answers(to: review)

        #expect(answers == FolderAnswers(ignores: ["node_modules/"], lineEndings: .crlf))
    }

    @Test func anLfTreeOrAFolderWithoutGitAnswersNone() {
        let plain = FolderReview(machineId: "build-server", localFolder: "/home/user/notes", repository: false,
                                 ignores: [".DS_Store"])

        let answers = ServerLaunch.answers(to: plain)

        #expect(answers.lineEndings == LineEndingChoice.none)
        #expect(answers.ignores == [".DS_Store"])
    }

    @Test func onlyAFolderWithoutACopyAsksForTheReview() {
        let review = Self.review()

        #expect(ServerLaunch.review(in: .folderNotMapped(LaunchOutcome.FolderNotMapped(review: review))) == review)
        #expect(ServerLaunch.review(in: .started(LaunchOutcome.Started(launchId: "ab12"))) == nil)
        #expect(ServerLaunch.review(in: .folderMissing(LaunchOutcome.FolderMissing(folder: Self.site))) == nil)
    }

    @Test func aMappingMadeLaunchesAgain() {
        let made = FolderState(machineId: "build-server", localFolder: Self.site,
                               serverFolder: "/home/agents-toolkit/projects/site-0a1b2c3d", activity: .preparing)

        let next = ServerLaunch.afterMap(.mapped(FolderMapOutcome.Mapped(folder: made)), review: Self.review(),
                                         texts: .english)

        #expect(next == .launchAgain)
    }

    @Test func aRefusalIsToldAsAFailedLaunchWithItsDetail() {
        let refused = FolderMapOutcome.refused(FolderMapOutcome.Refused(reason: .gitFailed, detail: "fatal: bad object"))

        let english = ServerLaunch.afterMap(refused, review: Self.review(), texts: .english)
        let russian = ServerLaunch.afterMap(refused, review: Self.review(), texts: .russian)

        #expect(english == .tell(.failed(LaunchOutcome.Failed(
            error: "The folder could not be prepared on the server: fatal: bad object"))))
        #expect(russian == .tell(.failed(LaunchOutcome.Failed(
            error: "Не удалось подготовить папку на сервере: fatal: bad object"))))
    }

    @Test func aSecondReviewAfterTheAnswersIsNoMappingEither() {
        let next = ServerLaunch.afterMap(.review(FolderMapOutcome.Review(folder: Self.review())), review: Self.review(),
                                         texts: .english)

        #expect(next == .tell(.failed(LaunchOutcome.Failed(
            error: "The folder could not be prepared on the server: \(Self.site)"))))
    }

    @Test func onlyAServersLaunchWaitsBehindAPlaceholder() {
        let server = LaunchRequest(folder: Self.site, accountId: "main", machineId: "build-server")
        let local = LaunchRequest(folder: Self.site, accountId: "main")
        let named = LaunchRequest(folder: Self.site, accountId: "main", machineId: MachineIds.local)
        let first = ServerLaunch.placeholderId()

        #expect(ServerLaunch.waitsOnServer(server))
        #expect(!ServerLaunch.waitsOnServer(local))
        #expect(!ServerLaunch.waitsOnServer(named))
        #expect(first.hasPrefix("pending-"))
        #expect(first != ServerLaunch.placeholderId())
    }

    @MainActor
    @Test func newAgentStaysBusyFromThePendingCallUntilItsAgentOpens() {
        let actions = RecordingActions()
        let model = CardModel(actions: actions)
        let placeholder = ServerLaunch.placeholderId()
        let launch = "0123456789abcdef0123456789abcdef"

        model.launchStarted(placeholder)
        #expect(model.isLaunching)
        model.launchStarted(launch)
        model.launchSettled(placeholder)
        #expect(model.isLaunching)
        model.launchSettled(launch)
        #expect(!model.isLaunching)
        model.launchStarted(placeholder)
        model.launchSettled(placeholder)
        #expect(!model.isLaunching)
    }

    private static func review() -> FolderReview {
        FolderReview(machineId: "build-server", localFolder: site, repository: true)
    }
}
