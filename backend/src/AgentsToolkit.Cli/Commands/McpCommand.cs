using AgentsToolkit.Cli.Mcp;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     The tray's MCP server as an agent starts it (docs/open-session/PLAN.md): lets the agent open sessions of other
///     agents. Its stdout is the protocol's and nothing else; it ends when the agent closes its stdin.
/// </summary>
internal sealed class McpCommand(AppPaths paths) : Command
{
    public override string Name => ToolsServer.CommandName;

    public override string Usage =>
        """
        mcp [--server] [--open-session] [--headless]
            The tray's MCP server (stdio) in an agent's settings: lets the agent open sessions of other agents through the
            running tray app, with a prompt typed into their input and not sent (--open-session), and run them without a
            terminal (--headless). --server: the entry of an agent on a server; it works on that server only, through
            the tray's part there.
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override IReadOnlyCollection<string> Flags =>
        [ToolsServer.ServerFlag, ToolsServer.OpenSessionFlag, ToolsServer.HeadlessFlag];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var onServer = arguments.Has(ToolsServer.ServerFlag);
        var folder = Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder);
        ITray tray = onServer ? new ServerTray(folder, logger) : new DesktopTray(folder, logger);
        var server = new McpServer(ToolsFor(arguments, tray, onServer), BackendBuild.Current ?? "0", logger,
            onServer ? "on this server" : "on the user's computer and the servers it is linked with");
        await server.RunAsync(new StandardStreams(Console.OpenStandardInput(), Console.OpenStandardOutput()));
        return ExitCodes.Ok;
    }

    /// <summary>The tools the entry in the agent's settings allows; the backend checks the settings again.</summary>
    private static IReadOnlyList<IMcpTool> ToolsFor(Arguments arguments, ITray tray, bool onServer)
    {
        IReadOnlyList<IMcpTool> open = arguments.Has(ToolsServer.OpenSessionFlag) ? [new OpenSessionTool(tray, onServer)] : [];
        IReadOnlyList<IMcpTool> headless = arguments.Has(ToolsServer.HeadlessFlag)
            ? [new RunHeadlessTool(tray), new HeadlessResultTool(tray), new StopHeadlessTool(tray)]
            : [];
        return [.. open, .. headless, new ListTargetsTool(tray)];
    }
}
