using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>
///     Keeps the tray's MCP server in the folders of this computer's subscriptions as the settings say
///     (<see cref="Domain.Config.AppConfig.AgentSessions" />): set while something is allowed, removed when nothing is.
///     A folder that fails is logged and the others go on.
/// </summary>
/// <param name="onServer">The machine is a server: its agents' tools reach that server only.</param>
public sealed class ToolsConnections(AppState state, IAgentsService agents, string cli, ILogger<ToolsConnections> logger,
    bool onServer = false)
{
    private readonly Lock _gate = new();
    private string? _reconciled;
    private bool _watching;

    /// <summary>The folders brought to the settings now, then again whenever the settings or the subscriptions change.</summary>
    public void Start()
    {
        lock (_gate)
        {
            if (_watching) return;

            _watching = true;
        }

        state.Changed += (_, _) =>
        {
            if (Signature() != _reconciled) _ = Task.Run(Reconcile);
        };
        _ = Task.Run(Reconcile);
    }

    public void Reconcile()
    {
        lock (_gate)
        {
            _reconciled = Signature();
            var server = ToolsServer.For(cli, state.Config.AgentSessions, onServer);
            foreach (var agent in agents.All)
            foreach (var folder in SubscriptionFolders.For(state.Accounts, agent.Kind, agent.Subscriptions.MainFolder,
                         state.Paths))
                if (Directory.Exists(folder.Path))
                    Apply(agent.Tools, folder.Path, server);
        }
    }

    private void Apply(IToolsConnection connection, string folder, ToolsServer? server)
    {
        try
        {
            switch (connection.Apply(folder, server))
            {
                case null:
                    logger.LogWarning("agent sessions: {Folder} has an MCP server '{Name}' of its own; it stays", folder,
                        ToolsServer.Name);
                    break;
                case true:
                    logger.LogInformation("agent sessions: {Folder} {Outcome}", folder,
                        server is null ? "without the tray's server" : "has " + string.Join(' ', server.Arguments));
                    break;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            logger.LogWarning("agent sessions: {Folder} was not changed: {Message}", folder, error.Message);
        }
    }

    /// <summary>What the folders depend on: the setting and this computer's subscriptions.</summary>
    private string Signature()
    {
        return state.Config.AgentSessions + "|" + string.Join(',',
            state.Accounts.Accounts.Where(account => account.IsLocal).Select(account => $"{account.Agent}:{account.Id}"));
    }
}
