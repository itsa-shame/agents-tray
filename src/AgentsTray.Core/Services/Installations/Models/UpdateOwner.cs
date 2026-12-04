namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>Who replaces an install with a newer version.</summary>
public enum UpdateOwner
{
    /// <summary>The agent itself, in the background (Claude native and npm, the Antigravity CLI).</summary>
    Agent,

    /// <summary>A package manager, when the user runs it (Homebrew, WinGet, apt…).</summary>
    PackageManager,

    /// <summary>Only the user, by hand (Codex: it offers an update, the user starts it).</summary>
    User
}