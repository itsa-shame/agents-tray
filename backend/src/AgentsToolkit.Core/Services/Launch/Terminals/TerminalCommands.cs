using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.Launch.Terminals;

public static class TerminalCommands
{
    /// <summary><c>run --sign-in</c>'s switch for Codex's remote sign-in (<c>codex login --device-auth</c>): a server's.</summary>
    public const string DeviceAuthOption = "--device-auth";

    /// <summary><c>run</c>'s option for the launch's ticket (<see cref="LaunchRequest.Ticket" />), which its runner reports.</summary>
    public const string TicketOption = "--ticket";

    /// <summary>
    ///     A terminal running Neovim takes no <c>NVIM</c> from the tray's environment: the tray's Neovim plugin leaves a
    ///     Neovim alone that has it (one started inside another's terminal, as git's editor).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string?> WithoutNvim =
        new Dictionary<string, string?> { ["NVIM"] = null };

    /// <param name="linuxTerminal">The terminal emulator on Linux (see <see cref="LinuxTerminals.Resolve" />).</param>
    public static ITerminalCommands For(HostOs os, string? linuxTerminal = null)
    {
        return os switch
        {
            HostOs.Windows => new WindowsTerminalCommands(),
            HostOs.MacOS => new MacTerminalCommands(),
            _ => new LinuxTerminalCommands(linuxTerminal ?? LinuxTerminals.Fallback)
        };
    }

    /// <summary>
    ///     The CLI arguments that start an agent, after the CLI path: Claude's subscription, or the agent and a
    ///     subscription besides its main one; for an agent on a server, the server, the launch and, for a new session,
    ///     the server's folder (<see cref="ServerRun" />).
    /// </summary>
    internal static List<string> RunArguments(HostOs os, LaunchRequest request, ServerRun? server = null)
    {
        var arguments = AgentArguments(os, request);
        if (server is null) return arguments;

        arguments.AddRange([AttachCommands.MachineOption, server.MachineId, IdeRequest.LaunchOption, server.LaunchId]);
        if (server.ServerFolder is { } folder)
            arguments.AddRange([AttachCommands.NewFlag, AttachCommands.ServerFolderOption, folder]);
        return arguments;
    }

    private static List<string> AgentArguments(HostOs os, LaunchRequest request)
    {
        Validate(os, request);
        List<string> arguments = request.Agent == AgentKind.Claude
            ? ["run", "--account", request.AccountId]
            : ["run", "--agent", AgentKinds.Code(request.Agent)];
        if (request.Agent != AgentKind.Claude && !IsMainAccount(request.Agent, request.AccountId))
            arguments.AddRange(["--account", request.AccountId]);

        if (request.ResumeSessionId is not null) arguments.AddRange(["--resume", request.ResumeSessionId]);

        if (request.SignIn)
            arguments.Add("--sign-in");
        else if (request.ConfigId is { } config) arguments.AddRange(["--config", config]);

        if (request.Ticket is { } ticket) arguments.AddRange([TicketOption, ticket]);

        return arguments;
    }

    /// <summary>The CLI arguments of a switch, after the CLI path; the paths and the version are checked first.</summary>
    internal static List<string> SwitchArguments(HostOs os, SwitchRequest request)
    {
        RequireFullPath(os, request.Install, nameof(request));
        RequireFullPath(os, request.Folder, nameof(request));
        var version = SemanticVersion.Parse(request.Version)?.ToString()
                      ?? throw new ArgumentException($"Not a version: {request.Version}", nameof(request));
        return ["switch", "--agent", AgentKinds.Code(request.Agent), "--install", request.Install, "--to", version];
    }

    internal static List<string> InstallArguments(HostOs os, InstallRequest request)
    {
        RequireFullPath(os, request.Folder, nameof(request));
        return ["install", "--agent", AgentKinds.Code(request.Agent), "--method", InstallPlans.Code(request.Method)];
    }

    internal static List<string> UninstallArguments(HostOs os, UninstallRequest request)
    {
        RequireFullPath(os, request.Install, nameof(request));
        RequireFullPath(os, request.Folder, nameof(request));
        return ["uninstall", "--agent", AgentKinds.Code(request.Agent), "--install", request.Install];
    }

    /// <summary>
    ///     The agent's own login and folder: its main subscription (Claude's main id counts too, as older callers passed
    ///     it).
    /// </summary>
    public static bool IsMainAccount(AgentKind agent, string accountId)
    {
        return accountId == AccountsState.MainIdOf(agent) || accountId == AccountsState.MainId;
    }

    internal static void Validate(HostOs os, LaunchRequest request)
    {
        if (!Host.IsFullPath(os, request.Folder))
            throw new ArgumentException($"Not a full path: {request.Folder}", nameof(request));

        if (!Ids.IsAccountId(request.AccountId))
            throw new ArgumentException("The account id is not valid.", nameof(request));

        if (request.ResumeSessionId is not null && !Ids.IsSessionId(request.ResumeSessionId))
            throw new ArgumentException("The session id is not valid.", nameof(request));

        if (request.ConfigId is not null && !LaunchConfigs.IsId(request.ConfigId))
            throw new ArgumentException("The configuration id is not valid.", nameof(request));

        if (request.Ticket is not null && !IdeRequest.IsId(request.Ticket))
            throw new ArgumentException("The launch's ticket is not valid.", nameof(request));

        if (request.SignIn && request.ResumeSessionId is not null)
            throw new ArgumentException("A sign-in does not resume a session.", nameof(request));
    }

    internal static void RequireFullPath(HostOs os, string path, string parameter)
    {
        if (!Host.IsFullPath(os, path)) throw new ArgumentException($"Not a full path: {path}", parameter);
    }
}