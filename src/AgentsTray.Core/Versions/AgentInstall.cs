using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Versions;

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

/// <summary>
///     One install of an agent: how it was installed, the file the tray would run, its version (null when unknown), the
///     versions kept on disk next to it (Claude's versions folder, Codex's releases, the app's Antigravity backups) and
///     its
///     package id (npm package, Homebrew cask or WinGet id).
/// </summary>
public sealed record AgentInstall(AgentKind Agent, InstallMethod Method, string Executable, string? Version)
{
    public IReadOnlyList<string> KeptVersions { get; init; } = [];

    public string? PackageId { get; init; }

    /// <summary>Who updates it: Codex never replaces itself; Claude and agy do unless they came from a package manager.</summary>
    public UpdateOwner Updates => (Agent, Method) switch
    {
        (_, InstallMethod.Homebrew or InstallMethod.WinGet or InstallMethod.SystemPackage) =>
            UpdateOwner.PackageManager,
        (AgentKind.Codex, _) => UpdateOwner.User,
        (_, InstallMethod.Other) => UpdateOwner.User,
        _ => UpdateOwner.Agent
    };
}

/// <summary>Every install of one agent found on the machine, in the order they were found.</summary>
/// <param name="OnPath">What a terminal runs for the agent's command: the first match on PATH, or null.</param>
public sealed record AgentInstalls(AgentKind Agent, IReadOnlyList<AgentInstall> Installs, string? OnPath)
{
    /// <summary>The Codex app-server daemon package's version (it updates itself); null for other agents or without one.</summary>
    public string? DaemonVersion { get; init; }

    public bool IsEmpty => Installs.Count == 0;

    /// <summary>
    ///     The install the tray runs while none is chosen, as the locator picks it: the agent's own installer's place
    ///     (Claude native, Codex standalone, the agy script), else what PATH runs, else the first one found.
    /// </summary>
    public AgentInstall? Default =>
        Installs.FirstOrDefault(install =>
            install.Method is InstallMethod.Native or InstallMethod.Standalone or InstallMethod.Script)
        ?? Installs.FirstOrDefault(install => OnPath is not null && SamePath(install.Executable, OnPath))
        ?? Installs.FirstOrDefault();

    public AgentInstall? Find(string? executable)
    {
        return executable is null ? null : Installs.FirstOrDefault(install => SamePath(install.Executable, executable));
    }

    public static AgentInstalls None(AgentKind agent)
    {
        return new AgentInstalls(agent, [], null);
    }

    /// <summary>Paths compare without case on Windows and macOS (their usual file systems), with it on Linux.</summary>
    public static bool SamePath(string first, string second)
    {
        return string.Equals(Normalize(first), Normalize(second),
            OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }

    internal static string Normalize(string path)
    {
        return path.TrimEnd('\\', '/');
    }
}

/// <summary>Asks an executable for its version (<c>--version</c>) when its files do not tell it.</summary>
public interface IVersionProbe
{
    string? Version(AgentKind agent, string executable);
}

/// <summary>The version Windows' uninstall entries record for a package (WinGet writes one per package).</summary>
public interface IUninstallRegistry
{
    string? DisplayVersion(string keyName);
}