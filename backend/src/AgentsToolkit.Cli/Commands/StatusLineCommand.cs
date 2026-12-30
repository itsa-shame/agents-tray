using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.StatusLine;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Claude Code runs this after every reply, the Antigravity CLI on every change of the agent's
///     state, with the session's state as JSON on stdin. It saves the context, state and limits for the
///     tray and prints nothing, so the status line stays empty. With valid arguments it always exits 0:
///     a failure here must never disturb the session.
/// </summary>
internal sealed class StatusLineCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "statusline";

    public override string Usage =>
        """
        statusline [--agent claude|antigravity]
            The status-line command of Claude Code (default) or of the Antigravity CLI: saves the session's context,
            state and rate limits for the tray; prints nothing.
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override IReadOnlyCollection<string> Options => ["--agent"];

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var statusLines = new StatusLineService(agents, paths);
        statusLines.Save(arguments.Agent(AgentKind.Claude, statusLines.Agents), Console.OpenStandardInput(), logger);
        return Task.FromResult(ExitCodes.Ok);
    }
}