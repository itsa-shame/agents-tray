namespace AgentsTray.Sandbox.Agents.Claude;

/// <summary>
///     Claude Code's background updater for a native install: at the start of a session it asks the release bucket for
///     its channel's version (<c>autoUpdatesChannel</c>: <c>latest</c>, or <c>stable</c>) and, when that is newer than its
///     own, installs it the way <c>claude install</c> does; the session keeps running the old build. Off with
///     DISABLE_AUTOUPDATER, DISABLE_UPDATES or CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC, in the environment or the
///     settings' <c>env</c>. Installs by npm and package managers are left to them.
/// </summary>
public sealed class ClaudeUpdater(ClaudeInstaller installer, ClaudeSettings settings)
{
    public bool Enabled => !Switches.Any(name => settings.Variable(name) is { Length: > 0 } value && value != "0");

    private static readonly string[] Switches =
        ["DISABLE_AUTOUPDATER", "DISABLE_UPDATES", "CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC"];

    /// <summary>The version it updated to; null when it did not check or there was nothing newer.</summary>
    public async Task<string?> CheckAsync(string ownVersion)
    {
        if (!Enabled || !IsNativeInstall(Environment.ProcessPath)) return null;

        var channel = settings.Setting("autoUpdatesChannel") == "stable" ? "stable" : "latest";
        var available = await installer.ResolveAsync(channel);
        if (available is null || !IsNewer(available, ownVersion)) return null;

        return await installer.RunAsync(ownVersion, available, TextWriter.Null) == 0 ? available : null;
    }

    public static bool IsNewer(string candidate, string current)
    {
        return Version.TryParse(candidate, out var next) && Version.TryParse(current, out var now) && next > now;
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
