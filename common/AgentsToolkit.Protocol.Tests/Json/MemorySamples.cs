using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Protocol.Tests.Json;

/// <summary>The shared memory's samples (docs/protocol/samples.md, the memory part): neutral data only.</summary>
public static class MemorySamples
{
    /// <summary>Enabled a moment ago: the store's build is on its way.</summary>
    public static MemoryInfo Downloading { get; } = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Downloading,
        Executable = @"C:\Users\user\AppData\Local\AgentsToolkit\memory\3.7.5\ai-memory.exe",
        DataFolder = @"C:\Users\user\AppData\Local\AgentsToolkit\memory\data",
        DownloadedBytes = 12_582_912,
        DownloadBytes = 30_041_099
    };

    /// <summary>The store runs; <c>memory.info</c> measured its data folder.</summary>
    public static MemoryInfo Running { get; } = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Running,
        Installed = true,
        Executable = "/home/user/.local/share/AgentsToolkit/memory/3.7.5/ai-memory",
        DataFolder = "/home/user/.local/share/AgentsToolkit/memory/data",
        Url = "http://127.0.0.1:49374",
        DataBytes = 1_048_576
    };

    /// <summary>Enabled, but the download was not the pinned archive.</summary>
    public static MemoryInfo Failed { get; } = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Failed,
        Executable = "/home/user/.local/share/AgentsToolkit/memory/3.7.5/ai-memory",
        DataFolder = "/home/user/.local/share/AgentsToolkit/memory/data",
        Problem = MemoryProblem.HashMismatch,
        Error = "ai-memory-linux-x86_64.tar.gz.part has SHA-256 00ff, not the pinned e957"
    };

    /// <summary>A server that has the Linux build and the link, with the store answering there.</summary>
    public static MachineMemory Linked { get; } = new("3.7.5", true, true) { Archive = "ai-memory-linux-x86_64.tar.gz" };

    /// <summary>
    ///     What the agents' folders hold: one project's notes of Claude Code in two types, one group imported before,
    ///     and Codex's handbook, which is about no project.
    /// </summary>
    public static IReadOnlyList<MemoryImportGroup> ImportGroups { get; } =
    [
        new(AgentKind.Claude, "acme-site", "feedback", 3, 2),
        new(AgentKind.Claude, "acme-site", "project", 5, 0),
        new(AgentKind.Codex, MemoryImportGroup.AllProjects, "handbook", 1, 1)
    ];

    /// <summary>The browser's list after a search: a page an agent added and a server's agent changed, and an imported one.</summary>
    public static IReadOnlyList<MemoryPageInfo> Pages { get; } =
    [
        new("default", "acme-site", "facts/ports.md", "Ports", "fact",
            new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero),
            new MemoryWriter(MemoryWriterKind.Agent)
                { Agent = AgentKind.Claude, AccountId = "main", SessionId = "11111111-2222-4333-8444-555555555555" },
            new DateTimeOffset(2026, 12, 21, 9, 30, 0, TimeSpan.Zero),
            new MemoryWriter(MemoryWriterKind.Agent) { MachineId = "build" })
        {
            Versions = 2, Snippet = "The site listens on 8080."
        },
        new("default", MemoryImportGroup.AllProjects, "imported/codex/memory.md", "memory", "fact",
            new DateTimeOffset(2026, 12, 16, 17, 0, 0, TimeSpan.Zero),
            new MemoryWriter(MemoryWriterKind.Import) { Agent = AgentKind.Codex },
            new DateTimeOffset(2026, 12, 16, 17, 0, 0, TimeSpan.Zero),
            new MemoryWriter(MemoryWriterKind.Import) { Agent = AgentKind.Codex })
    ];

    /// <summary>A page opened: its text and its two versions.</summary>
    public static MemoryPageText Page { get; } = new("The site listens on 8080.\n",
    [
        new("01a2b1a0-996f-7a60-8671-88dfa9ba25a2", new DateTimeOffset(2026, 12, 21, 9, 30, 0, TimeSpan.Zero),
            new MemoryWriter(MemoryWriterKind.Agent) { MachineId = "build" }, 26),
        new("01a2b1a0-96f4-7242-9993-06f6c5a043de", new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero),
            new MemoryWriter(MemoryWriterKind.User), 20)
    ]) { VersionId = "01a2b1a0-996f-7a60-8671-88dfa9ba25a2", CanEdit = true };

    /// <summary>What a version changed, in two places.</summary>
    public static IReadOnlyList<MemoryDiffLine> Diff { get; } =
    [
        new(MemoryDiffLineKind.Context, "# Ports"), new(MemoryDiffLineKind.Removed, "8000"),
        new(MemoryDiffLineKind.Added, "8080"), new(MemoryDiffLineKind.Gap, ""), new(MemoryDiffLineKind.Added, "end")
    ];

    /// <summary>An import the store took all but one note of.</summary>
    public static MemoryImportResult Imported { get; } = new(2, 3, 1) { Error = "page body exceeds the size limit" };
}
