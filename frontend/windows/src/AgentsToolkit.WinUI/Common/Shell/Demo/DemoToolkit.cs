using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.WinUI.Common.Shell.Demo;

/// <summary>
///     A made-up shared toolkit for <c>--screenshots</c> (docs/shared-toolkit/PLAN.md): the demo backend keeps none, so
///     the Toolkit page is shown these facts over the demo's subscriptions.
/// </summary>
public static class DemoToolkit
{
    /// <summary>Enabled over the four subscriptions, one of them unread, with a skill that differs between two.</summary>
    public static ToolkitInfo On(DateTimeOffset now)
    {
        return new ToolkitInfo
        {
            Enabled = true,
            Counts =
            [
                new ToolkitCount(ToolkitKind.Skills, 6), new ToolkitCount(ToolkitKind.Rules, 3),
                new ToolkitCount(ToolkitKind.Agents, 2), new ToolkitCount(ToolkitKind.Servers, 4)
            ],
            Folders =
            [
                new ToolkitFolderInfo("local/main", null, "main"),
                new ToolkitFolderInfo("local/work", null, "work"),
                new ToolkitFolderInfo("local/codex", null, "codex"),
                new ToolkitFolderInfo("local/antigravity", null, "antigravity") { Failed = 1 }
            ],
            Conflicts =
            [
                new ToolkitConflictInfo("skills/review",
                [
                    new ToolkitVariantInfo("a", ["local/main", "local/work"])
                    {
                        Text = "---\nname: review\ndescription: Review a change before it is merged\n---\n\n" +
                               "Read the diff, then the tests. Name each problem with its file and line."
                    },
                    new ToolkitVariantInfo("b", ["local/codex"])
                    {
                        Text = "---\nname: review\ndescription: Review a change before it is merged\n---\n\n" +
                               "Read every changed file in full. List the problems by severity."
                    }
                ]) { Kind = ToolkitKind.Skills, Name = "review" }
            ],
            LastPass = now.AddMinutes(-2)
        };
    }
}
