namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     Where the server part lives on a server (docs/remote-agents/PLAN.md, Server layout), relative to the service
///     user's home, where ssh starts a command. The install folder of each build is linked as <c>current</c>, as the
///     Linux desktop installer does; the build behind it is checked by the hello's build. The names that differ on a
///     server set up by an older version are <see cref="ServerNames" />.
/// </summary>
public static class ServerLayout
{
    /// <summary>The CLI's command that carries the machine protocol over ssh's stdin and stdout.</summary>
    public const string RelayCommand = "relay";

    /// <summary>The server part's process, beside the CLI: it answers the machine protocol and keeps the runners.</summary>
    public const string ServerName = "agents-toolkit-server";

    /// <summary>Where the vendors' installers put the agents' CLIs (S6): first on PATH for everything the server part starts.</summary>
    public const string Bin = ".local/bin";

    /// <summary>
    ///     <paramref name="path" /> with the service user's <see cref="Bin" /> first (once): a machine's own copy of an
    ///     agent elsewhere on PATH (an npm one in <c>/usr/local/bin</c>) must not win over the one the tray installed.
    /// </summary>
    public static string PathWithBin(string home, string? path)
    {
        var bin = home.TrimEnd('/') + "/" + Bin;
        var rest = (path ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries).Where(entry => entry != bin);
        return string.Join(':', [bin, .. rest]);
    }

    /// <summary>The server part's process in <paramref name="folder" />, with the OS's extension (tests run it anywhere).</summary>
    public static string ServerIn(string folder)
    {
        return Path.Combine(folder, OperatingSystem.IsWindows() ? ServerName + ".exe" : ServerName);
    }
}
