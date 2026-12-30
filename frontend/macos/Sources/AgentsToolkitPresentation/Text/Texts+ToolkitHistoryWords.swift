import AgentsToolkitProtocol
import Foundation

/// A line of an entry's diff as the history's sheet shows it (docs/toolkit-history/PLAN.md, T7): a part's heading, a
/// changed or unchanged line with its sign, or a note (a binary file's sizes, line endings, a gap between hunks).
public struct ToolkitDiffRow: Sendable, Hashable, Identifiable {
    public let index: Int
    public let text: String
    public let isHeader: Bool
    public let isAdded: Bool
    public let isRemoved: Bool

    /// `toolkit-diff-line:<index>`.
    public var id: String { "toolkit-diff-line:\(index)" }
}

/// The toolkit's history in words (the Windows client's ToolkitHistoryWords). Folders are named by the caller
/// (`local/work` → "Work (Claude)"); one no longer known is named as the record kept it.
extension Texts {
    /// The entries a line names before it ends with "…".
    static let toolkitShownEntries = 3

    public func toolkitCause(_ cause: ToolkitHistoryCause) -> String {
        switch cause {
        case .started: toolkitCauseStarted
        case .pass: toolkitCausePass
        case .merge: toolkitCauseMerge
        case .join: toolkitCauseJoin
        case .resolve: toolkitCauseResolve
        case .restore: toolkitCauseRestore
        case .undo: toolkitCauseUndo
        case .off: toolkitCauseOff
        }
    }

    public func toolkitHistoryChange(_ change: ToolkitHistoryChange) -> String {
        switch change {
        case .added: toolkitHistoryAdded
        case .changed: toolkitHistoryChanged
        case .removed: toolkitHistoryRemoved
        }
    }

    /// "Changed in a subscription · from Main (Claude)".
    public func toolkitRecordTitle(_ record: ToolkitHistoryRecordInfo, folderName: (String) -> String) -> String {
        var seen = Set<String>()
        let origins = record.entries.flatMap(\.origins).filter { seen.insert($0).inserted }
            .map { toolkitHistoryFolder(record, $0, folderName: folderName) }
        let cause = toolkitCause(record.cause)
        return origins.isEmpty ? cause : "\(cause) · \(Texts.format(toolkitHistoryFrom, origins.joined(separator: ", ")))"
    }

    /// "skill review — changed · rule style — added · …".
    public func toolkitRecordEntries(_ entries: [ToolkitHistoryEntryInfo]) -> String {
        var shown = entries.prefix(Self.toolkitShownEntries).map { toolkitHistoryEntry($0.kind, $0.name, $0.change) }
        if entries.count > Self.toolkitShownEntries { shown.append("…") }
        return shown.joined(separator: " · ")
    }

    /// "skill review — changed".
    public func toolkitHistoryEntry(_ kind: ToolkitKind, _ name: String, _ change: ToolkitHistoryChange) -> String {
        "\(toolkitEntry(kind, name)) — \(toolkitHistoryChange(change))"
    }

    /// An entry from its written key (`skills/review`): "skill review".
    public func toolkitKeyText(_ key: String) -> String {
        guard let slash = key.firstIndex(of: "/") else { return key }
        let kind = ToolkitKind(rawValue: String(key[..<slash])) ?? .servers
        return toolkitEntry(kind, String(key[key.index(after: slash)...]))
    }

    /// A folder by today's names; one no longer known by the names the record kept.
    public func toolkitHistoryFolder(_ record: ToolkitHistoryRecordInfo, _ id: String,
                                     folderName: (String) -> String) -> String {
        let name = folderName(id)
        guard name == id, let kept = record.folders.first(where: { $0.id == id }) else { return name }
        return kept.machine.map { "\(kept.subscription) · \($0)" } ?? kept.subscription
    }

    /// A part of an entry: a skill's file by its path, else its kind ("Claude's own file").
    public func toolkitPart(_ text: ToolkitTextDiff) -> String {
        switch text.kind {
        case .file: text.name
        case .body: toolkitTextBody
        case .instructions: toolkitTextInstructions
        case .settings: toolkitTextSettings
        case .native: Texts.format(toolkitTextNative, Self.toolkitAgent(text.name))
        case .hiddenNative: Texts.format(toolkitTextHidden, Self.toolkitAgent(text.name))
        }
    }

    /// The agent of a native format (`claude-rule`, `codex-agent`, `agy-server`).
    public static func toolkitAgent(_ format: String) -> String {
        switch format.split(separator: "-", maxSplits: 1).first.map(String.init) ?? format {
        case "claude": AgentKind.claude.displayName
        case "codex": AgentKind.codex.displayName
        case "agy": AgentKind.antigravity.displayName
        default: format
        }
    }

    /// An entry's diff as lines: each part's heading, its hunks with a gap between them, or a note.
    public func toolkitDiffRows(_ texts: [ToolkitTextDiff]) -> [ToolkitDiffRow] {
        var rows: [(String, Bool, Bool, Bool)] = []
        for text in texts {
            rows.append(("\(toolkitPart(text)) — \(toolkitHistoryChange(text.change))", true, false, false))
            if text.binary {
                rows.append((Texts.format(toolkitDiffBinary, Self.size(text.oldSize), Self.size(text.newSize)),
                             false, false, false))
            } else if text.onlyLineEndings {
                rows.append((toolkitDiffLineEndings, false, false, false))
            }
            for (index, hunk) in text.hunks.enumerated() {
                if index > 0 { rows.append(("⋯", false, false, false)) }
                for line in hunk.lines {
                    switch line.kind {
                    case .added: rows.append(("+ " + line.text, false, true, false))
                    case .removed: rows.append(("− " + line.text, false, false, true))
                    case .context: rows.append(("  " + line.text, false, false, false))
                    }
                }
            }
        }
        return rows.enumerated().map { index, row in
            ToolkitDiffRow(index: index, text: row.0, isHeader: row.1, isAdded: row.2, isRemoved: row.3)
        }
    }

    private static func size(_ bytes: Int64?) -> String {
        bytes.map(String.init) ?? "—"
    }
}
