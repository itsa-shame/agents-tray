using AgentsTray.Core.Agents;
using AgentsTray.Core.IO;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Settings;

namespace AgentsTray.Cli;

/// <summary>
/// Adds or removes this helper as the status-line command of Claude Code (~/.claude/settings.json)
/// or of the Antigravity CLI (~/.gemini/antigravity-cli/settings.json), with a backup of the file.
/// </summary>
internal static class SettingsCommands
{
    public static int Install(string[] args, FileLog log) => Edit(args, log, install: true);

    public static int Uninstall(string[] args, FileLog log) => Edit(args, log, install: false);

    /// <summary>The settings file, how the command is written there, and how its block is added and removed.</summary>
    private sealed record Target(
        string SettingsPath,
        string Command,
        Func<string?, string, (string Json, StatusLineOutcome Outcome)> With,
        Func<string, string, (string Json, bool Removed)> Without);

    /// <summary>
    /// --command-path names the CLI the way the status line should reach it: the Linux installer
    /// passes the stable "current" symlink, while the process itself only knows the resolved folder.
    /// </summary>
    private static int Edit(string[] args, FileLog log, bool install)
    {
        if (!TryParse(args, out var agent, out var exe))
        {
            Console.Error.WriteLine("Expected [--agent claude|antigravity] [--command-path <full path>].");
            return 2;
        }

        if (exe is null)
        {
            Console.Error.WriteLine("Cannot tell where this executable lives.");
            return 1;
        }

        var target = agent == AgentKind.Antigravity
            ? new Target(AntigravityPaths.Default().SettingsFile, AgySettingsEditor.CommandFor(Host.Current, exe),
                AgySettingsEditor.WithStatusLine, AgySettingsEditor.WithoutStatusLine)
            : new Target(ClaudePaths.Default().SettingsFile, ClaudeSettingsEditor.CommandFor(exe),
                ClaudeSettingsEditor.WithStatusLine, ClaudeSettingsEditor.WithoutStatusLine);
        try
        {
            var existing = File.Exists(target.SettingsPath) ? File.ReadAllText(target.SettingsPath) : null;
            return install ? Install(target, existing, log) : Uninstall(target, existing, log);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            log.Error("settings: could not update " + target.SettingsPath, error);
            Console.Error.WriteLine($"Could not update {target.SettingsPath}: {error.Message}");
            return 1;
        }
    }

    private static bool TryParse(string[] args, out AgentKind agent, out string? exe)
    {
        agent = AgentKind.Claude;
        exe = Environment.ProcessPath;
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--agent" when AgentKinds.Parse(value) is AgentKind.Claude or AgentKind.Antigravity:
                    agent = AgentKinds.Parse(value)!.Value;
                    i++;
                    break;
                case "--command-path" when value is not null && Path.IsPathFullyQualified(value):
                    exe = value;
                    i++;
                    break;
                default:
                    return false;
            }
        }

        return true;
    }

    private static int Install(Target target, string? existing, FileLog log)
    {
        var (json, outcome) = target.With(existing, target.Command);
        switch (outcome)
        {
            case StatusLineOutcome.AlreadySet:
                Console.WriteLine($"Status line already set in {target.SettingsPath}");
                return 0;
            case StatusLineOutcome.Conflict:
                Console.Error.WriteLine($"{target.SettingsPath} already has another statusLine; left it unchanged.");
                return 3;
            default:
                Write(target.SettingsPath, existing, json);
                log.Info($"settings: status line set to '{target.Command}' in {target.SettingsPath}");
                Console.WriteLine($"Status line added to {target.SettingsPath}: {target.Command}");
                return 0;
        }
    }

    private static int Uninstall(Target target, string? existing, FileLog log)
    {
        if (existing is null)
        {
            Console.WriteLine("No settings file; nothing to remove.");
            return 0;
        }

        var (json, removed) = target.Without(existing, target.Command);
        if (!removed)
        {
            Console.WriteLine("The status line is not this helper's; nothing removed.");
            return 0;
        }

        Write(target.SettingsPath, existing, json);
        log.Info($"settings: status line removed from {target.SettingsPath}");
        Console.WriteLine($"Status line removed from {target.SettingsPath}");
        return 0;
    }

    private static void Write(string settingsPath, string? existing, string json)
    {
        if (existing is not null)
        {
            File.WriteAllText($"{settingsPath}.bak-agents-tray-{DateTime.Now:yyyyMMdd-HHmmss}", existing);
        }

        SharedFile.WriteAllTextAtomic(settingsPath, json);
    }
}
