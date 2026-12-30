using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.WinUI.Common.Shell.Demo;

/// <summary>
///     A made-up history of the shared toolkit for <c>--screenshots</c> (docs/toolkit-history/PLAN.md): the demo
///     backend keeps none, so the Toolkit page and the history's sheet are shown these changes.
/// </summary>
public static class DemoToolkitHistory
{
    private const string Edit = "20261218-101500-000-000";

    /// <summary>An edit from one subscription, a settled conflict, a restore and the first merge, newest first.</summary>
    public static ToolkitHistoryPageInfo Page(DateTimeOffset now)
    {
        return new ToolkitHistoryPageInfo(
        [
            EditRecord(now.AddMinutes(-12)),
            new ToolkitHistoryRecordInfo("20261218-093000-000-000", now.AddHours(-1), ToolkitHistoryCause.Restore,
                [new ToolkitHistoryEntryInfo(ToolkitKind.Rules, "style", ToolkitHistoryChange.Changed)]),
            new ToolkitHistoryRecordInfo("20261217-170500-000-000", now.AddDays(-1), ToolkitHistoryCause.Resolve,
            [
                new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed)
                {
                    Origins = ["local/codex"]
                }
            ]),
            new ToolkitHistoryRecordInfo("20261217-160000-000-000", now.AddDays(-1).AddHours(-1), ToolkitHistoryCause.Merge,
            [
                new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Added),
                new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "release-notes", ToolkitHistoryChange.Added),
                new ToolkitHistoryEntryInfo(ToolkitKind.Rules, "style", ToolkitHistoryChange.Added),
                new ToolkitHistoryEntryInfo(ToolkitKind.Servers, "docs", ToolkitHistoryChange.Added)
            ])
        ]);
    }

    /// <summary>The newest change open: a skill's text and an MCP server's variable changed.</summary>
    public static ToolkitChangeInfo Change(DateTimeOffset now)
    {
        return new ToolkitChangeInfo(EditRecord(now.AddMinutes(-12)),
        [
            new ToolkitEntryChangeInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed)
            {
                Texts =
                [
                    new ToolkitTextDiff(ToolkitTextKind.File, "SKILL.md", ToolkitHistoryChange.Changed)
                    {
                        Hunks =
                        [
                            new ToolkitDiffHunk(4, 4,
                            [
                                Line(ToolkitDiffLineKind.Context, "---"),
                                Line(ToolkitDiffLineKind.Context, ""),
                                Line(ToolkitDiffLineKind.Removed, "Read the diff, then the tests."),
                                Line(ToolkitDiffLineKind.Added, "Read the diff, then the tests, then the docs it touches."),
                                Line(ToolkitDiffLineKind.Context, "Name each problem with its file and line.")
                            ])
                        ]
                    }
                ],
                CanRestore = true,
                InUndo = true
            },
            new ToolkitEntryChangeInfo(ToolkitKind.Servers, "docs", ToolkitHistoryChange.Changed)
            {
                CanRestore = true,
                InUndo = true
            }
        ]) { CanUndo = true };
    }

    private static ToolkitHistoryRecordInfo EditRecord(DateTimeOffset at)
    {
        return new ToolkitHistoryRecordInfo(Edit, at, ToolkitHistoryCause.Pass,
        [
            new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed) { Origins = ["local/work"] },
            new ToolkitHistoryEntryInfo(ToolkitKind.Servers, "docs", ToolkitHistoryChange.Changed) { Origins = ["local/work"] }
        ]);
    }

    private static ToolkitDiffLine Line(ToolkitDiffLineKind kind, string text)
    {
        return new ToolkitDiffLine(kind, text);
    }
}
