namespace AgentsTray.Core.Services.Toolkit.Models;

/// <summary>Why a folder does not hold an entry of the toolkit (docs/shared-toolkit/PLAN.md, K6); the clients word each.</summary>
public enum NotHereReason
{
    /// <summary>The folder's agent cannot have it (an SSE server for Codex).</summary>
    Unsupported,

    /// <summary>The folder keeps an entry of that name that is not the toolkit's to replace (a skill synced from claude.ai).</summary>
    Protected,

    /// <summary>It would not run on the folder's machine (a program named by a Windows path, on Linux).</summary>
    OtherOs
}
