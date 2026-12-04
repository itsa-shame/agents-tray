namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>How an agent got onto the machine: each way its official documentation (or its package managers) knows.</summary>
public enum InstallMethod
{
    /// <summary>Claude Code's native installer: <c>~/.local/bin/claude</c> over <c>~/.local/share/claude/versions</c>.</summary>
    Native,

    /// <summary>A global npm package (any prefix).</summary>
    Npm,

    /// <summary>A global bun package (Codex handles it in its updater).</summary>
    Bun,

    /// <summary>Claude Code's old local npm install in <c>~/.claude/local</c>.</summary>
    LegacyLocal,

    /// <summary>A Homebrew cask (macOS, Linux).</summary>
    Homebrew,

    /// <summary>A WinGet portable package (Windows).</summary>
    WinGet,

    /// <summary>A Linux distribution package (apt, dnf, apk).</summary>
    SystemPackage,

    /// <summary>Codex's standalone installer (<c>~/.codex/packages/standalone</c>).</summary>
    Standalone,

    /// <summary>The Antigravity CLI's install script (<c>%LOCALAPPDATA%\agy\bin</c>, <c>~/.local/bin</c>).</summary>
    Script,

    /// <summary>Something else on PATH: a downloaded binary, a manager the app does not know.</summary>
    Other
}