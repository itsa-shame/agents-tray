using System.Globalization;
using AgentsTray.Core.IO;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Versions;

/// <summary>Whether an agent's updates are frozen, and the files or keys that say so (for the settings page's help).</summary>
public sealed record FreezeState(bool IsFrozen, IReadOnlyList<string> Places);

/// <summary>
///     Freezes and thaws the agents' own updates, each the documented way:
///     <list type="bullet">
///         <item>
///             Claude Code: <c>env.DISABLE_AUTOUPDATER = "1"</c> in <c>~/.claude/settings.json</c> (a dated backup
///             first, once a day).
///         </item>
///         <item>
///             Codex: <c>check_for_update_on_startup = false</c> in every Codex folder's config.toml (the main one and
///             each
///             subscription's), and the app-server daemon's updater off where the daemon package is installed.
///         </item>
///         <item>Antigravity CLI: <c>AGY_CLI_DISABLE_AUTO_UPDATE=true</c> in the user's environment (it has no setting).</item>
///     </list>
///     The state is always read back from those places, so a change made by hand shows as it is.
/// </summary>
public sealed class UpdateFreeze(
    string claudeSettingsFile,
    Func<IReadOnlyList<string>> codexHomes,
    IUserEnvironment userEnvironment,
    Func<DateTime> now)
{
    public const string AgyVariable = "AGY_CLI_DISABLE_AUTO_UPDATE";

    public FreezeState State(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Claude => new FreezeState(ClaudeUpdateSettings.IsFrozen(VersionFiles.TryRead(claudeSettingsFile)),
                [claudeSettingsFile]),
            AgentKind.Codex => CodexState(),
            _ => new FreezeState(ClaudeUpdateSettings.IsTruthy(userEnvironment.Get(AgyVariable)),
                [userEnvironment.Where])
        };
    }

    /// <summary>
    ///     Writes the switch; throws <see cref="IOException" />, <see cref="UnauthorizedAccessException" /> or
    ///     <see cref="FormatException" />.
    /// </summary>
    public void Set(AgentKind agent, bool frozen)
    {
        switch (agent)
        {
            case AgentKind.Claude:
                SetClaude(frozen);
                break;
            case AgentKind.Codex:
                foreach (var home in ExistingCodexHomes()) SetCodex(home, frozen);

                break;
            default:
                userEnvironment.Set(AgyVariable, frozen ? "true" : null);
                break;
        }
    }

    private FreezeState CodexState()
    {
        var homes = ExistingCodexHomes();
        var places = homes.SelectMany(home =>
            HasDaemon(home) ? [ConfigFile(home), DaemonSettings(home)] : new[] { ConfigFile(home) }).ToList();
        var frozen = homes.Count > 0 && homes.All(home =>
            CodexUpdateConfig.IsFrozen(VersionFiles.TryRead(ConfigFile(home)))
            && (!HasDaemon(home) || CodexDaemonSettings.IsFrozen(VersionFiles.TryRead(DaemonSettings(home)))));
        return new FreezeState(frozen, places);
    }

    private void SetClaude(bool frozen)
    {
        var existing = VersionFiles.TryRead(claudeSettingsFile);
        var updated = ClaudeUpdateSettings.With(existing, frozen);
        if (existing == updated) return;

        if (existing is not null) BackUpOncePerDay(claudeSettingsFile, existing);

        Directory.CreateDirectory(Path.GetDirectoryName(claudeSettingsFile)!);
        SharedFile.WriteAllTextAtomic(claudeSettingsFile, updated);
    }

    private static void SetCodex(string home, bool frozen)
    {
        var config = ConfigFile(home);
        var existing = VersionFiles.TryRead(config);
        var updated = CodexUpdateConfig.With(existing, frozen);
        if (existing != updated && (existing is not null || frozen)) SharedFile.WriteAllTextAtomic(config, updated);

        if (HasDaemon(home))
        {
            var daemon = DaemonSettings(home);
            var current = VersionFiles.TryRead(daemon);
            var next = CodexDaemonSettings.With(current, frozen);
            if (current != next && (current is not null || frozen))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(daemon)!);
                SharedFile.WriteAllTextAtomic(daemon, next);
            }
        }
    }

    /// <summary>The same kind of backup the status-line installer makes, at most one a day.</summary>
    private void BackUpOncePerDay(string file, string content)
    {
        var day = now().ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var folder = Path.GetDirectoryName(file)!;
        var name = Path.GetFileName(file);
        if (Directory.EnumerateFiles(folder, $"{name}.bak-agents-tray-{day}-*").Any()) return;

        File.WriteAllText(Path.Combine(folder, $"{name}.bak-agents-tray-{now():yyyyMMdd-HHmmss}"), content);
    }

    private List<string> ExistingCodexHomes()
    {
        return codexHomes().Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string ConfigFile(string home)
    {
        return Path.Combine(home, "config.toml");
    }

    private static string DaemonSettings(string home)
    {
        return Path.Combine(home, "app-server-daemon", "settings.json");
    }

    private static bool HasDaemon(string home)
    {
        return Directory.Exists(Path.Combine(home, "packages", "app-server-daemon"));
    }
}