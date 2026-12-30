import AgentsToolkitProtocol
import Foundation

/// A launch of a server's subscription (docs/protocol/methods.md, `launch.launch` and Folders). In a folder without a
/// copy there the backend answers `folderNotMapped` with a review; the app answers it with the defaults, unattended
/// (`folders.map`), and launches again once: that call waits for the first pass. While a server's launch call is
/// pending, "New agent" looks busy through a placeholder launch, settled when the call returns.
public enum ServerLaunch {
    /// What comes after `folders.map` with the answers.
    public enum AfterMap: Sendable, Equatable {
        /// The mapping is made: the same request once more.
        case launchAgain
        /// No mapping: told as the launch's outcome.
        case tell(LaunchOutcome)
    }

    /// A placeholder launch's id: never one the backend gives (those are 32 hex digits).
    public static func placeholderId() -> String {
        "pending-" + UUID().uuidString.lowercased()
    }

    /// Whether the call goes to a server, whose answer may wait for a folder's first pass: the card then looks busy
    /// until it returns.
    public static func waitsOnServer(_ request: LaunchRequest) -> Bool {
        !MachineIds.isLocal(request.machineId)
    }

    /// The review a launch asks to answer first: the folder has no copy on the server yet.
    public static func review(in outcome: LaunchOutcome) -> FolderReview? {
        guard case .folderNotMapped(let missing) = outcome else { return nil }
        return missing.review
    }

    /// The review answered as proposed: its own patterns, and a CRLF working tree kept as it is (the server's repository
    /// converts), which needs nothing committed first.
    public static func answers(to review: FolderReview) -> FolderAnswers {
        FolderAnswers(ignores: review.ignores, lineEndings: review.crlf != nil ? .crlf : LineEndingChoice.none)
    }

    /// After `folders.map` with the answers: launch again when the mapping is there; a refusal is a failed launch, with
    /// its detail.
    public static func afterMap(_ outcome: FolderMapOutcome, review: FolderReview, texts: Texts) -> AfterMap {
        switch outcome {
        case .mapped:
            .launchAgain
        case .refused(let refused):
            .tell(.failed(LaunchOutcome.Failed(error: Texts.format(texts.folderMapRefused, refused.detail))))
        case .review:
            // Answers were given: a second review means nothing was stored.
            .tell(.failed(LaunchOutcome.Failed(error: Texts.format(texts.folderMapRefused, review.localFolder))))
        }
    }
}
