using AgentsToolkit.Domain.Versions;
using AgentsToolkit.Sandbox.Storage.Claude;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Claude;

/// <summary>
///     Claude Code's background updater for a native install: at the start of a session it asks the release bucket for
///     its channel's version (<c>autoUpdatesChannel</c>: <c>latest</c>, or <c>stable</c>) and, when that is newer than its
///     own, installs it the way <c>claude install</c> does, printing nothing; the session keeps running the old build. Off
///     with DISABLE_AUTOUPDATER, DISABLE_UPDATES or CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC, in the environment or the
///     settings' <c>env</c>. Installs by npm and package managers are left to them.
/// </summary>
public sealed class ClaudeUpdater(ClaudeInstaller installer, ClaudeSettings settings, ILogger<ClaudeUpdater> logger)
{
    public bool Enabled => !Switches.Any(name => settings.Variable(name) is { Length: > 0 } value && value != "0");

    private static readonly string[] Switches =
        ["DISABLE_AUTOUPDATER", "DISABLE_UPDATES", "CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC"];

    public static bool IsNewer(string candidate, string current)
    {
        return SemanticVersion.Parse(candidate) is { } next && SemanticVersion.Parse(current) is { } now &&
               next.CompareTo(now) > 0;
    }

    /// <summary>The version it updated to; null when it did not check or there was nothing newer.</summary>
    public async Task<string?> CheckAsync(string ownVersion)
    {
        if (!Enabled || !IsNativeInstall(Environment.ProcessPath))
        {
            logger.LogDebug("Updater: not checking (enabled: {Enabled})", Enabled);
            return null;
        }

        var channel = settings.Setting("autoUpdatesChannel") == "stable" ? "stable" : "latest";
        var available = await installer.ResolveAsync(channel);
        if (available is null || !IsNewer(available, ownVersion))
        {
            logger.LogDebug("Updater: channel {Channel} offers {Available}, nothing newer than {Own}", channel,
                available ?? "nothing", ownVersion);
            return null;
        }

        var result = await installer.InstallAsync(ownVersion, available);
        if (result.Installed)
        {
            logger.LogDebug("Updater: installed {Version} from channel {Channel}", available, channel);
            return available;
        }

        logger.LogDebug("Updater: {Version} not installed: {Error}", available, result.Error);
        return null;
    }

    /// <summary>The native launcher or a kept build runs this process.</summary>
    private bool IsNativeInstall(string? executable)
    {
        if (executable is null) return false;

        var full = Path.GetFullPath(executable);
        return string.Equals(full, Path.GetFullPath(installer.Launcher), StringComparison.OrdinalIgnoreCase) ||
               full.StartsWith(Path.GetFullPath(installer.VersionsDir) + Path.DirectorySeparatorChar,
                   StringComparison.OrdinalIgnoreCase);
    }
}
