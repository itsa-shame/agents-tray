namespace AgentsTray.Core.Services.Remote.Models;

/// <summary>
///     Where the server part lives on a server (docs/remote-agents/PLAN.md, Server layout), relative to the service
///     user's home, where ssh starts a command. The install folder of each build is linked as <c>current</c>, as the
///     Linux desktop installer does; the build behind it is checked by the hello's build.
/// </summary>
public static class ServerLayout
{
    /// <summary>The dedicated user that owns the server part and runs the agents.</summary>
    public const string ServiceUser = "agents-tray";

    /// <summary>The installs of the backend and the CLI, one folder per build.</summary>
    public const string InstallRoot = ".local/lib/agents-tray";

    /// <summary>The build in use.</summary>
    public const string Current = InstallRoot + "/current";

    /// <summary>The CLI, by the path ssh's command runs it at.</summary>
    public const string Cli = Current + "/agents-tray-cli";

    /// <summary>The CLI's command that carries the backend's protocol over ssh's stdin and stdout.</summary>
    public const string RelayCommand = "relay";
}
