import AgentsToolkitProtocol
import Foundation
import Observation

/// The review before a folder's first copy to a server (decisions 18 and 19; `folders.map` without answers): what the
/// folder is (a repository: history by git; else plain files), git's rules and the paths git ignores now (not copied,
/// shown), the own patterns (editable; the default list for a folder without git), and for a CRLF tree the line-ending
/// question with LF recommended (refused while there are uncommitted changes). Confirm gives the answers; the app maps
/// the folder with them and, for a launch, launches again (the Windows client's FolderReviewViewModel).
@MainActor
@Observable
public final class FolderReviewModel {
    public let review: FolderReview
    public let texts: Texts
    /// "Copy and start" for a launch, "Copy" from the settings.
    public let forLaunch: Bool
    /// The own patterns as typed, one a line.
    public var ownPatterns = "" { didSet { if ownPatterns != oldValue { error = nil } } }
    /// LF, the recommendation, unless uncommitted changes refuse it; then CRLF.
    public private(set) var lineEndings = LineEndingChoice.none
    public private(set) var error: String?
    public var isBusy = false
    /// The answers were confirmed (checked here first); the app maps the folder with them.
    public var onConfirmed: ((FolderAnswers) -> Void)?
    /// Cancel: nothing is mapped (the window's close says the same).
    public var onCancelled: (() -> Void)?

    private let machineName: String

    public init(review: FolderReview, machineName: String, forLaunch: Bool, texts: Texts) {
        self.review = review
        self.machineName = machineName
        self.forLaunch = forLaunch
        self.texts = texts
        ownPatterns = IgnoreLines.text(review.ignores)
        lineEndings = review.crlf.map { $0.uncommitted ? .crlf : .lf } ?? LineEndingChoice.none
    }

    public var title: String { Texts.format(texts.reviewTitle, machineName) }
    public var intro: String { Texts.format(texts.reviewIntro, review.localFolder, machineName) }
    public var kindText: String { review.repository ? texts.reviewRepository : texts.reviewPlainFolder }

    /// Git's rules as the synchronization's patterns, one a line; "none" without them.
    public var gitRulesText: String {
        review.gitIgnores.isEmpty ? texts.gitRulesNone : review.gitIgnores.joined(separator: "\n")
    }

    public var hasGitRules: Bool { review.repository }

    public var ignoredNowText: String {
        let more = review.ignoredNow.count >= FolderReviewLimits.maxIgnoredNow
            ? "\n" + Texts.format(texts.reviewIgnoredMore, FolderReviewLimits.maxIgnoredNow) : ""
        return review.ignoredNow.joined(separator: "\n") + more
    }

    public var hasIgnoredNow: Bool { !review.ignoredNow.isEmpty }
    public var hasCrlf: Bool { review.crlf != nil }
    public var crlfText: String { review.crlf.map { Texts.format(texts.reviewCrlfText, $0.files) } ?? "" }
    public var switchToLf: Bool { lineEndings == .lf }
    public var keepCrlf: Bool { lineEndings == .crlf }
    /// The tree has uncommitted changes: LF cannot be chosen until they are committed.
    public var lfBlocked: Bool { review.crlf?.uncommitted == true }
    public var confirmText: String { forLaunch ? texts.reviewConfirmLaunch : texts.reviewConfirmMap }
    public var hasError: Bool { error != nil }

    public func chooseLf() {
        if !lfBlocked { lineEndings = .lf }
    }

    public func chooseCrlf() {
        lineEndings = .crlf
    }

    /// The answers as the review shows them now; nil (and the error shown) when a pattern does not read.
    public func answers() -> FolderAnswers? {
        let patterns = IgnoreLines.patterns(ownPatterns)
        if let invalid = IgnoreLines.firstInvalid(patterns) {
            error = Texts.format(texts.ignoreInvalid, invalid)
            return nil
        }
        return FolderAnswers(ignores: patterns, lineEndings: hasCrlf ? lineEndings : LineEndingChoice.none)
    }

    public func confirm() {
        guard !isBusy, let answers = answers() else { return }
        onConfirmed?(answers)
    }

    public func cancel() {
        onCancelled?()
    }
}

/// The C# Domain's FolderReview limits.
public enum FolderReviewLimits {
    /// The paths git ignores now that a review lists at most.
    public static let maxIgnoredNow = 200
}
