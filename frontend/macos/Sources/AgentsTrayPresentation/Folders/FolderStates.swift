import AgentsTrayProtocol
import Foundation

/// A mapping's state in a few words, and how much it wants the user (its colour).
public struct FolderStatus: Sendable, Hashable {
    public let text: String
    public let level: StateLevel

    public init(_ text: String, _ level: StateLevel) {
        self.text = text
        self.level = level
    }
}

/// A folder mapping in words (docs/protocol/types.md, FolderState): a problem first, then the conflicts, then what the
/// synchronization does; the progress of a download or the first pass as files and bytes, and as a fraction for a bar.
/// The Machines page's table, its details and the card's launch line use these; the same rules in the three clients
/// (the Windows client's FolderStates).
public enum FolderStates {
    /// The state column: its text and how much it wants the user. A branch that moved on both sides counts with the
    /// conflicts (FolderMark: the card's mark follows the same order).
    public static func status(_ folder: FolderState, _ texts: Texts) -> FolderStatus {
        if folder.activity == .paused { return FolderStatus(texts.folderPausedState, .caution) }
        if folder.problems.contains(where: { !FolderMark.isDiverged($0) }) {
            return FolderStatus(texts.folderProblemState, .critical)
        }
        let count = FolderMark.toResolve(folder)
        if count > 0 { return FolderStatus(texts.conflictCount(count), .critical) }
        return switch folder.activity {
        case .preparing: FolderStatus(preparingText(folder, texts), .busy)
        case .firstPass:
            FolderStatus(progress(folder.progress, texts).map { Texts.format(texts.folderFirstPass, $0) }
                ?? texts.folderCopying, .busy)
        case .syncing: FolderStatus(texts.folderSyncing, .busy)
        case .stopped: FolderStatus(texts.folderStoppedState, .critical)
        case .inStep, .paused: FolderStatus(texts.folderInStep, .normal)
        }
    }

    /// What a preparing mapping waits for: Mutagen's download (with its progress), the session, the history.
    public static func preparingText(_ folder: FolderState, _ texts: Texts) -> String {
        switch folder.preparing {
        case .download: Texts.format(texts.folderPreparingDownload, progress(folder.progress, texts) ?? "…")
        case .history: texts.folderPreparingHistory
        default: texts.folderPreparingConnecting
        }
    }

    /// "files: 120 of 300 · 3.4 MB of 12 MB"; a download counts bytes only; nil without progress. A total the backend
    /// does not know yet is left out ("files: 120").
    public static func progress(_ progress: FolderProgress?, _ texts: Texts) -> String? {
        guard let progress else { return nil }
        var parts: [String] = []
        if progress.files > 0 || (progress.totalFiles ?? 0) > 0 {
            parts.append(progress.totalFiles.map { Texts.format(texts.progressFiles, progress.files, $0) }
                ?? Texts.format(texts.progressFilesSoFar, progress.files))
        }
        if progress.bytes > 0 || (progress.totalBytes ?? 0) > 0 {
            let done = Formatting.size(progress.bytes, texts)
            parts.append(progress.totalBytes.map { Texts.format(texts.progressBytes, done, Formatting.size($0, texts)) }
                ?? done)
        }
        return parts.isEmpty ? nil : parts.joined(separator: " · ")
    }

    /// How far, 0 to 100, by bytes when their total is known, else by files; nil when neither total is.
    public static func percent(_ progress: FolderProgress?) -> Double? {
        guard let progress else { return nil }
        if let bytes = progress.totalBytes, bytes > 0 { return clamp(100 * Double(progress.bytes) / Double(bytes)) }
        if let files = progress.totalFiles, files > 0 { return clamp(100 * Double(progress.files) / Double(files)) }
        return nil
    }

    /// A mapping a launch waits for: preparing or in its first pass.
    public static func isBeforeFirstPassEnd(_ folder: FolderState) -> Bool {
        folder.activity == .preparing || folder.activity == .firstPass
    }

    /// "history synced 2m ago"; nil before the first exchange.
    public static func exchangedText(_ folder: FolderState, _ texts: Texts, now: Date) -> String? {
        folder.exchangedAt.map { Texts.format(texts.historyExchanged, Formatting.duration(from: $0, to: now, texts)) }
    }

    private static func clamp(_ value: Double) -> Double {
        min(max(value, 0), 100)
    }
}

/// A mapping's own patterns as a text box shows them, one a line: the lines read back (blank ones and spaces at the
/// ends left out, each pattern once, in order), and the first line that is not a pattern Mutagen would read
/// (`FolderIgnores.isValid`), so the save can be refused before the backend is asked.
public enum IgnoreLines {
    public static func text(_ patterns: [String]) -> String {
        patterns.joined(separator: "\n")
    }

    public static func patterns(_ text: String?) -> [String] {
        var seen = Set<String>()
        // By newline characters: Swift reads "\r\n" as one character, which a split on "\n" would not cut.
        return (text ?? "").split(omittingEmptySubsequences: false, whereSeparator: \.isNewline)
            .map { $0.trimmingCharacters(in: .whitespacesAndNewlines) }
            .filter { !$0.isEmpty && seen.insert($0).inserted }
    }

    /// The first pattern that does not read; nil when every one does.
    public static func firstInvalid(_ patterns: [String]) -> String? {
        patterns.first { !FolderIgnores.isValid($0) }
    }
}
