using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.WinUI.Common.Shell.Demo;

/// <summary>
///     A made-up shared memory store for <c>--screenshots</c> (docs/shared-memory/PLAN.md): the demo backend keeps none,
///     so the Memory page is shown these facts.
/// </summary>
public static class DemoMemory
{
    /// <summary>Enabled, downloaded and running, with some pages in its data folder.</summary>
    public static MemoryInfo Running(string dataFolder)
    {
        var memory = Path.Combine(dataFolder, "memory");
        return new MemoryInfo("3.7.5")
        {
            Enabled = true,
            State = MemoryState.Running,
            Installed = true,
            Executable = Path.Combine(memory, "3.7.5", "ai-memory.exe"),
            DataFolder = Path.Combine(memory, "data"),
            Url = "http://127.0.0.1:49374",
            DataBytes = 4_812_000
        };
    }

    /// <summary>A few pages of made-up projects, the last changed first, by an agent, a session and an import.</summary>
    public static IReadOnlyList<MemoryPageInfo> Pages(DateTimeOffset now)
    {
        var main = Agent(AgentKind.Claude, "main");
        var codex = Agent(AgentKind.Codex, "codex");
        var import = new MemoryWriter(MemoryWriterKind.Import) { Agent = AgentKind.Claude };
        return
        [
            Page("acme-site", "decisions/session-store.md", "Sessions live in Redis", "decision", now.AddDays(-3), main,
                now.AddMinutes(-25), codex, 2),
            Page("acme-site", "sessions/11111111-2222-4333-8444-555555555555.md", "Fix the login redirect", "session",
                now.AddHours(-3), main, now.AddHours(-3), main, 1),
            Page("billing-api", "gotchas/invoice-rounding.md", "Invoices round per line", "gotcha", now.AddDays(-1), codex,
                now.AddDays(-1), codex, 1),
            Page(MemoryImportGroup.AllProjects, "imported/claude/commit-style.md", "commit-style", "rule",
                now.AddDays(-6), import, now.AddDays(-6), import, 1)
        ];
    }

    /// <summary>The text of a made-up page with a version per write.</summary>
    public static MemoryPageText Text(MemoryPageInfo page)
    {
        return new MemoryPageText("""
            # Sessions live in Redis

            The site keeps its sessions in Redis, not in the database.

            - Key: `session:<id>`, 30 minutes since the last request.
            - The admin panel reads the same keys; it never writes them.
            - A deploy does not sign anyone out.

            **Why:** the sessions table was the busiest one and slowed every page.
            """,
        [
            new MemoryPageVersion("2", page.Changed, page.ChangedBy, 312),
            new MemoryPageVersion("1", page.Added, page.AddedBy, 240)
        ]) { VersionId = "2", CanEdit = true };
    }

    private static MemoryWriter Agent(AgentKind agent, string account)
    {
        return new MemoryWriter(MemoryWriterKind.Agent)
            { Agent = agent, AccountId = account, SessionId = "11111111-2222-4333-8444-555555555555" };
    }

    private static MemoryPageInfo Page(string project, string path, string title, string kind, DateTimeOffset added,
        MemoryWriter addedBy, DateTimeOffset changed, MemoryWriter changedBy, int versions)
    {
        return new MemoryPageInfo("default", project, path, title, kind, added, addedBy, changed, changedBy)
            { Versions = versions };
    }
}
