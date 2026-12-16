using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Memory;

namespace AgentsTray.Protocol.Tests.Json;

/// <summary>The shared memory's samples (docs/protocol/samples.md, the memory part): neutral data only.</summary>
public static class MemorySamples
{
    /// <summary>Enabled a moment ago: the store's build is on its way.</summary>
    public static MemoryInfo Downloading { get; } = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Downloading,
        Executable = @"C:\Users\user\AppData\Local\AgentsTray\memory\3.7.5\ai-memory.exe",
        DataFolder = @"C:\Users\user\AppData\Local\AgentsTray\memory\data",
        DownloadedBytes = 12_582_912,
        DownloadBytes = 30_041_099
    };

    /// <summary>The store runs; <c>memory.info</c> measured its data folder.</summary>
    public static MemoryInfo Running { get; } = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Running,
        Installed = true,
        Executable = "/home/user/.local/share/AgentsTray/memory/3.7.5/ai-memory",
        DataFolder = "/home/user/.local/share/AgentsTray/memory/data",
        Url = "http://127.0.0.1:49374",
        DataBytes = 1_048_576
    };

    /// <summary>Enabled, but the download was not the pinned archive.</summary>
    public static MemoryInfo Failed { get; } = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Failed,
        Executable = "/home/user/.local/share/AgentsTray/memory/3.7.5/ai-memory",
        DataFolder = "/home/user/.local/share/AgentsTray/memory/data",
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

    /// <summary>An import the store took all but one note of.</summary>
    public static MemoryImportResult Imported { get; } = new(2, 3, 1) { Error = "page body exceeds the size limit" };
}
