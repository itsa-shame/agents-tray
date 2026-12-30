import AgentsToolkitProtocol
import Foundation

/// A made-up history of the shared toolkit for the screenshots (docs/toolkit-history/PLAN.md): the demo backend keeps
/// none, so the Toolkit page and the history's sheet are shown these changes (the Windows client's DemoToolkitHistory).
enum DemoToolkitHistory {
    static let edit = "20261218-101500-000-000"

    /// An edit from one subscription, a restore, a settled conflict and the first merge, newest first.
    static func page(now: Date) -> ToolkitHistoryPageInfo {
        ToolkitHistoryPageInfo(records: [
            editRecord(now.addingTimeInterval(-12 * 60)),
            ToolkitHistoryRecordInfo(id: "20261218-093000-000-000", time: now.addingTimeInterval(-3600), cause: .restore,
                                     entries: [ToolkitHistoryEntryInfo(kind: .rules, name: "style", change: .changed)]),
            ToolkitHistoryRecordInfo(id: "20261217-170500-000-000", time: now.addingTimeInterval(-86_400), cause: .resolve,
                                     entries: [ToolkitHistoryEntryInfo(kind: .skills, name: "review", change: .changed,
                                                                       origins: ["local/codex"])]),
            ToolkitHistoryRecordInfo(id: "20261217-160000-000-000", time: now.addingTimeInterval(-90_000), cause: .merge,
                                     entries: [ToolkitHistoryEntryInfo(kind: .skills, name: "review", change: .added),
                                               ToolkitHistoryEntryInfo(kind: .skills, name: "release-notes", change: .added),
                                               ToolkitHistoryEntryInfo(kind: .rules, name: "style", change: .added),
                                               ToolkitHistoryEntryInfo(kind: .servers, name: "docs", change: .added)]),
        ])
    }

    /// The newest change open: a skill's text and an MCP server's variable changed.
    static func change(now: Date) -> ToolkitChangeInfo {
        let lines = [
            ToolkitDiffLine(kind: .context, text: "---"),
            ToolkitDiffLine(kind: .context, text: ""),
            ToolkitDiffLine(kind: .removed, text: "Read the diff, then the tests."),
            ToolkitDiffLine(kind: .added, text: "Read the diff, then the tests, then the docs it touches."),
            ToolkitDiffLine(kind: .context, text: "Name each problem with its file and line."),
        ]
        return ToolkitChangeInfo(
            record: editRecord(now.addingTimeInterval(-12 * 60)),
            entries: [
                ToolkitEntryChangeInfo(kind: .skills, name: "review", change: .changed,
                                       texts: [ToolkitTextDiff(kind: .file, name: "SKILL.md", change: .changed,
                                                               hunks: [ToolkitDiffHunk(oldStart: 4, newStart: 4, lines: lines)])],
                                       canRestore: true, inUndo: true),
                ToolkitEntryChangeInfo(kind: .servers, name: "docs", change: .changed, canRestore: true, inUndo: true),
            ],
            canUndo: true)
    }

    private static func editRecord(_ at: Date) -> ToolkitHistoryRecordInfo {
        ToolkitHistoryRecordInfo(id: edit, time: at, cause: .pass, entries: [
            ToolkitHistoryEntryInfo(kind: .skills, name: "review", change: .changed, origins: ["local/work"]),
            ToolkitHistoryEntryInfo(kind: .servers, name: "docs", change: .changed, origins: ["local/work"]),
        ])
    }
}
