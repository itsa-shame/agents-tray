import AgentsToolkitProtocol
import Foundation

/// The texts of the folder screens: the Folder sync page, a mapping's state, when it last moved something and from
/// which side, conflicts and problems, its own patterns, the review before a folder's first copy, the Mutagen page,
/// sizes (docs/remote-agents/ui.md; the Windows client's
/// Texts.Folders.cs). The backend gives kinds and raw details; these word them.
extension Texts {
    public var settingsFolderSync: String { text("SettingsFolderSync") }
    public var settingsMutagen: String { text("SettingsMutagen") }
    public var searchWordsFolderSync: String { text("SearchWordsFolderSync") }
    public var searchWordsMutagen: String { text("SearchWordsMutagen") }
    public var machineFoldersLink: String { text("MachineFoldersLink") }
    public var folderSyncNoServers: String { text("FolderSyncNoServers") }
    public var folderSyncOpenMachines: String { text("FolderSyncOpenMachines") }
    public var columnSynced: String { text("ColumnSynced") }
    public var folderCopyField: String { text("FolderCopyField") }
    public var folderFilesField: String { text("FolderFilesField") }
    public var folderHistoryField: String { text("FolderHistoryField") }
    public var folderLineEndingsField: String { text("FolderLineEndingsField") }
    public var syncSourceLocal: String { text("SyncSourceLocal") }
    public var syncSourceServer: String { text("SyncSourceServer") }
    public var syncSourceBoth: String { text("SyncSourceBoth") }
    public var whenAgo: String { text("WhenAgo") }
    public var filesSynced: String { text("FilesSynced") }
    public var filesNotSyncedYet: String { text("FilesNotSyncedYet") }
    public var historyMoved: String { text("HistoryMoved") }
    public var historyNothingMoved: String { text("HistoryNothingMoved") }
    public var historyChecked: String { text("HistoryChecked") }
    public var historyNotRepository: String { text("HistoryNotRepository") }
    public var mutagenHelp: String { text("MutagenHelp") }
    public var mutagenVersionField: String { text("MutagenVersionField") }
    public var mutagenNotDownloaded: String { text("MutagenNotDownloaded") }
    public var mutagenProgramField: String { text("MutagenProgramField") }
    public var mutagenDataField: String { text("MutagenDataField") }
    public var mutagenDaemonField: String { text("MutagenDaemonField") }
    public var mutagenDaemonRunning: String { text("MutagenDaemonRunning") }
    public var mutagenDaemonStopped: String { text("MutagenDaemonStopped") }
    public var mutagenSessionsField: String { text("MutagenSessionsField") }
    public var mutagenNoSessions: String { text("MutagenNoSessions") }
    public var mutagenRefresh: String { text("MutagenRefresh") }
    public var columnServer: String { text("ColumnServer") }
    public var columnCycles: String { text("ColumnCycles") }
    public var mutagenSessionPaused: String { text("MutagenSessionPaused") }
    public var mutagenServerOff: String { text("MutagenServerOff") }
    public var mutagenNoMapping: String { text("MutagenNoMapping") }
    public var mutagenSideHere: String { text("MutagenSideHere") }
    public var mutagenSideServer: String { text("MutagenSideServer") }
    public var mutagenError: String { text("MutagenError") }
    public var machineFoldersField: String { text("MachineFoldersField") }
    public var machineFoldersHelp: String { text("MachineFoldersHelp") }
    public var columnLocalFolder: String { text("ColumnLocalFolder") }
    public var resumeNotMapped: String { text("ResumeNotMapped") }
    public var columnServerFolder: String { text("ColumnServerFolder") }
    public var addFolderMapping: String { text("AddFolderMapping") }
    public var unmapFolder: String { text("UnmapFolder") }
    public var exchangeNow: String { text("ExchangeNow") }
    public var noFolders: String { text("NoFolders") }
    public var folderPreparingDownload: String { text("FolderPreparingDownload") }
    public var folderPreparingConnecting: String { text("FolderPreparingConnecting") }
    public var folderPreparingHistory: String { text("FolderPreparingHistory") }
    public var folderFirstPass: String { text("FolderFirstPass") }
    public var folderCopying: String { text("FolderCopying") }
    public var folderInStep: String { text("FolderInStep") }
    public var folderSyncing: String { text("FolderSyncing") }
    public var folderPausedState: String { text("FolderPausedState") }
    public var folderStoppedState: String { text("FolderStoppedState") }
    public var folderProblemState: String { text("FolderProblemState") }
    public var conflictsOne: String { text("ConflictsOne") }
    public var conflictsFew: String { text("ConflictsFew") }
    public var conflictsMany: String { text("ConflictsMany") }
    public var progressFiles: String { text("ProgressFiles") }
    public var progressFilesSoFar: String { text("ProgressFilesSoFar") }
    public var progressBytes: String { text("ProgressBytes") }
    public var lineEndingsLf: String { text("LineEndingsLf") }
    public var lineEndingsCrlf: String { text("LineEndingsCrlf") }
    public var conflictsField: String { text("ConflictsField") }
    public var conflictsHelp: String { text("ConflictsHelp") }
    public var columnConflict: String { text("ColumnConflict") }
    public var conflictBothChanged: String { text("ConflictBothChanged") }
    public var conflictBothCreated: String { text("ConflictBothCreated") }
    public var conflictKindsDiffer: String { text("ConflictKindsDiffer") }
    public var conflictOther: String { text("ConflictOther") }
    public var keepLocal: String { text("KeepLocal") }
    public var keepServer: String { text("KeepServer") }
    public var divergedField: String { text("DivergedField") }
    public var divergedText: String { text("DivergedText") }
    public var problemsField: String { text("ProblemsField") }
    public var folderProblemDownload: String { text("FolderProblemDownload") }
    public var folderProblemUnsupported: String { text("FolderProblemUnsupported") }
    public var folderProblemDaemon: String { text("FolderProblemDaemon") }
    public var folderProblemSession: String { text("FolderProblemSession") }
    public var folderProblemConnection: String { text("FolderProblemConnection") }
    public var folderProblemScan: String { text("FolderProblemScan") }
    public var folderProblemTransition: String { text("FolderProblemTransition") }
    public var folderProblemHalted: String { text("FolderProblemHalted") }
    public var folderProblemGitMissing: String { text("FolderProblemGitMissing") }
    public var folderProblemHistory: String { text("FolderProblemHistory") }
    public var folderProblemDiverged: String { text("FolderProblemDiverged") }
    public var folderProblemHistoryWaits: String { text("FolderProblemHistoryWaits") }
    public var ignoresField: String { text("IgnoresField") }
    public var ignoresHelp: String { text("IgnoresHelp") }
    public var saveIgnores: String { text("SaveIgnores") }
    public var ignoreInvalid: String { text("IgnoreInvalid") }
    public var gitRulesField: String { text("GitRulesField") }
    public var gitRulesNone: String { text("GitRulesNone") }
    public var unmapTitle: String { text("UnmapTitle") }
    public var unmapText: String { text("UnmapText") }
    public var unmapKeepCopy: String { text("UnmapKeepCopy") }
    public var unmapDeleteCopy: String { text("UnmapDeleteCopy") }
    public var accessTitle: String { text("AccessTitle") }
    public var accessIntro: String { text("AccessIntro") }
    public var accessShared: String { text("AccessShared") }
    public var accessServersField: String { text("AccessServersField") }
    public var accessSecret: String { text("AccessSecret") }
    public var accessOtherField: String { text("AccessOtherField") }
    public var accessGuides: String { text("AccessGuides") }
    public var accessMemory: String { text("AccessMemory") }
    public var accessMemoryDetail: String { text("AccessMemoryDetail") }
    public var accessSessions: String { text("AccessSessions") }
    public var accessSessionsDetail: String { text("AccessSessionsDetail") }
    public var accessConfirm: String { text("AccessConfirm") }
    public var reviewTitle: String { text("ReviewTitle") }
    public var reviewIntro: String { text("ReviewIntro") }
    public var reviewRepository: String { text("ReviewRepository") }
    public var reviewPlainFolder: String { text("ReviewPlainFolder") }
    public var reviewIgnoredNow: String { text("ReviewIgnoredNow") }
    public var reviewIgnoredMore: String { text("ReviewIgnoredMore") }
    public var reviewOwnHelp: String { text("ReviewOwnHelp") }
    public var reviewCrlfTitle: String { text("ReviewCrlfTitle") }
    public var reviewCrlfText: String { text("ReviewCrlfText") }
    public var reviewCrlfLf: String { text("ReviewCrlfLf") }
    public var reviewCrlfLfDetail: String { text("ReviewCrlfLfDetail") }
    public var reviewCrlfKeep: String { text("ReviewCrlfKeep") }
    public var reviewCrlfKeepDetail: String { text("ReviewCrlfKeepDetail") }
    public var reviewCrlfUncommitted: String { text("ReviewCrlfUncommitted") }
    public var reviewConfirmLaunch: String { text("ReviewConfirmLaunch") }
    public var reviewConfirmMap: String { text("ReviewConfirmMap") }
    public var reviewFirstPassNote: String { text("ReviewFirstPassNote") }
    public var refusalFolderMissing: String { text("RefusalFolderMissing") }
    public var refusalLineEndingsNeeded: String { text("RefusalLineEndingsNeeded") }
    public var refusalUncommittedChanges: String { text("RefusalUncommittedChanges") }
    public var refusalGitFailed: String { text("RefusalGitFailed") }
    public var sizeBytes: String { text("SizeBytes") }
    public var sizeKilobytes: String { text("SizeKilobytes") }
    public var sizeMegabytes: String { text("SizeMegabytes") }
    public var sizeGigabytes: String { text("SizeGigabytes") }
    public var installsFieldOn: String { text("InstallsFieldOn") }

    /// The side a synchronized change came from: "from this computer", "from the server", "from both sides".
    public func syncSource(_ source: FolderSource) -> String {
        switch source {
        case .local: syncSourceLocal
        case .server: syncSourceServer
        case .both: syncSourceBoth
        }
    }

    /// "1 conflict", "3 конфликта".
    public func conflictCount(_ count: Int) -> String {
        "\(count) \(Plural.pick(language, count, one: conflictsOne, few: conflictsFew, many: conflictsMany))"
    }

    /// A conflict's shape in words.
    public func conflictText(_ kind: FolderConflictKind) -> String {
        switch kind {
        case .bothChanged: conflictBothChanged
        case .bothCreated: conflictBothCreated
        case .kindsDiffer: conflictKindsDiffer
        case .other: conflictOther
        }
    }

    /// A mapping's problem in words, with what to do; its raw detail is shown apart.
    public func folderProblemText(_ problem: FolderProblem) -> String {
        switch problem.kind {
        case .download: folderProblemDownload
        case .unsupported: folderProblemUnsupported
        case .daemon: folderProblemDaemon
        case .session: folderProblemSession
        case .connection: folderProblemConnection
        case .scan: Texts.format(folderProblemScan, problem.path ?? "?")
        case .transition: Texts.format(folderProblemTransition, problem.path ?? "?")
        case .halted: folderProblemHalted
        case .gitMissing: folderProblemGitMissing
        case .history: folderProblemHistory
        case .diverged: Texts.format(folderProblemDiverged, Texts.refName(problem.ref))
        case .historyWaits: folderProblemHistoryWaits
        }
    }

    /// Why `folders.map` made no mapping, with its raw detail where it names something.
    public func refusalText(_ reason: FolderRefusal, detail: String) -> String {
        switch reason {
        case .folderMissing: refusalFolderMissing
        case .lineEndingsNeeded: refusalLineEndingsNeeded
        case .uncommittedChanges: refusalUncommittedChanges
        case .invalidIgnore: Texts.format(ignoreInvalid, detail)
        case .gitFailed: Texts.format(refusalGitFailed, detail)
        }
    }

    /// A ref as people name it: `refs/heads/main` → `main`, `refs/tags/v1` → `v1`.
    public static func refName(_ reference: String?) -> String {
        guard let reference else { return "?" }
        for prefix in ["refs/heads/", "refs/tags/"] where reference.hasPrefix(prefix) {
            return String(reference.dropFirst(prefix.count))
        }
        return reference
    }
}
