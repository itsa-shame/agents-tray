using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Settings;

public enum StatusLineRemoval
{
    NoFile,
    NotOurs,
    Removed
}

/// <summary>
///     An agent's settings file and the status-line command that points at the helper: added only where the block is free
///     or already the helper's (at another path too), removed only when it is this exact command; the file is backed up
///     first as <c>settings.json.bak-agents-tray-*</c>. Used by <c>agents-tray-cli install-statusline</c> and by the macOS
///     app, which sets the status lines up whenever it installs its helper.
/// </summary>
public sealed class StatusLineFile
{
    private readonly Func<string?, string, (string Json, StatusLineOutcome Outcome)> _with;
    private readonly Func<string, string, (string Json, bool Removed)> _without;

    private StatusLineFile(
        string settingsPath,
        string command,
        Func<string?, string, (string Json, StatusLineOutcome Outcome)> with,
        Func<string, string, (string Json, bool Removed)> without)
    {
        SettingsPath = settingsPath;
        Command = command;
        _with = with;
        _without = without;
    }

    public string SettingsPath { get; }

    /// <summary>The command as the agent runs it, naming the helper at <c>helperPath</c>.</summary>
    public string Command { get; }

    public static StatusLineFile Claude(string settingsPath, string helperPath)
    {
        return new StatusLineFile(
            settingsPath, ClaudeSettingsEditor.CommandFor(helperPath), ClaudeSettingsEditor.WithStatusLine,
            ClaudeSettingsEditor.WithoutStatusLine);
    }

    public static StatusLineFile Antigravity(string settingsPath, HostOs os, string helperPath)
    {
        return new StatusLineFile(
            settingsPath, AgySettingsEditor.CommandFor(os, helperPath), AgySettingsEditor.WithStatusLine,
            AgySettingsEditor.WithoutStatusLine);
    }

    /// <summary>The agent's own settings file on this machine (Claude Code honours CLAUDE_CONFIG_DIR).</summary>
    public static StatusLineFile For(AgentKind agent, string helperPath)
    {
        return agent == AgentKind.Antigravity
            ? Antigravity(AntigravityPaths.Default().SettingsFile, Host.Current, helperPath)
            : Claude(ClaudePaths.Default().SettingsFile, helperPath);
    }

    /// <exception cref="IOException">The file could not be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or its folder is not writable.</exception>
    /// <exception cref="FormatException">The file is not a JSON object; it is left as it is.</exception>
    public StatusLineOutcome Install()
    {
        var existing = Read();
        var (json, outcome) = _with(existing, Command);
        if (outcome == StatusLineOutcome.Added) Write(existing, json);

        return outcome;
    }

    /// <inheritdoc cref="Install" path="/exception" />
    public StatusLineRemoval Uninstall()
    {
        var existing = Read();
        if (existing is null) return StatusLineRemoval.NoFile;

        var (json, removed) = _without(existing, Command);
        if (!removed) return StatusLineRemoval.NotOurs;

        Write(existing, json);
        return StatusLineRemoval.Removed;
    }

    private string? Read()
    {
        return File.Exists(SettingsPath) ? File.ReadAllText(SettingsPath) : null;
    }

    private void Write(string? existing, string json)
    {
        if (existing is not null)
            File.WriteAllText($"{SettingsPath}.bak-agents-tray-{DateTime.Now:yyyyMMdd-HHmmss}", existing);

        SharedFile.WriteAllTextAtomic(SettingsPath, json);
    }
}