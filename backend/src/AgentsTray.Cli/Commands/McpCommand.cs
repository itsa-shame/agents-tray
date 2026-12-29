using AgentsTray.Cli.Mcp;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Services.AgentTools;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     The tray's MCP server as an agent starts it (docs/open-session/PLAN.md): lets the agent open sessions of other
///     agents. Its stdout is the protocol's and nothing else; it ends when the agent closes its stdin.
/// </summary>
internal sealed class McpCommand(AppPaths paths) : Command
{
    public override string Name => ToolsServer.CommandName;

    public override string Usage =>
        """
        mcp [--open-session] [--headless]
            The tray's MCP server (stdio) in an agent's settings: lets the agent open sessions of other agents through the
            running tray app, with a prompt typed into their input and not sent (--open-session), and run them without a
            terminal (--headless).
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override IReadOnlyCollection<string> Flags => [ToolsServer.OpenSessionFlag, ToolsServer.HeadlessFlag];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var tray = new TrayConnection(Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder), logger);
        var server = new McpServer(ToolsFor(arguments, tray), BackendBuild.Current ?? "0",
            logger);
        await server.RunAsync(new StandardStreams(Console.OpenStandardInput(), Console.OpenStandardOutput()));
        return ExitCodes.Ok;
    }

    /// <summary>The tools the entry in the agent's settings allows; the backend checks the settings again.</summary>
    private static IReadOnlyList<IMcpTool> ToolsFor(Arguments arguments, TrayConnection tray)
    {
        IReadOnlyList<IMcpTool> open = arguments.Has(ToolsServer.OpenSessionFlag) ? [new OpenSessionTool(tray)] : [];
        IReadOnlyList<IMcpTool> headless = arguments.Has(ToolsServer.HeadlessFlag)
            ? [new RunHeadlessTool(tray), new HeadlessResultTool(tray), new StopHeadlessTool(tray)]
            : [];
        return [.. open, .. headless, new ListTargetsTool(tray)];
    }
}
