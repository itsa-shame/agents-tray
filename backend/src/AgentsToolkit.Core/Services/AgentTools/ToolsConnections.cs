using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>
///     Keeps the tray's MCP server in the folders of this computer's subscriptions as the settings say: each has the
///     entry with the token it was given (<see cref="AppConfig.AgentTokens" />), and none without one; with it goes the
///     skill about the server when the token brings it (<see cref="ToolsSkill" />). A folder that fails is logged and the
///     others go on.
/// </summary>
/// <param name="onServer">
///     The machine is a server: its agents' tools reach that server only, and every subscription has the same entry while
///     the computer that links it allows something (<see cref="AppConfig.AgentSessions" />).
/// </param>
public sealed class ToolsConnections(AppState state, IAgentsService agents, string cli, ILogger<ToolsConnections> logger,
    bool onServer = false)
{
    private readonly Lock _gate = new();
    private Wanted? _reconciled;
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
            if (Now() != _reconciled) _ = Task.Run(Reconcile);
        };
        _ = Task.Run(Reconcile);
    }

    public void Reconcile()
    {
        lock (_gate)
        {
            _reconciled = Now();
            foreach (var agent in agents.All)
            foreach (var folder in SubscriptionFolders.For(state.Accounts, agent.Kind, agent.Subscriptions.MainFolder,
                         state.Paths))
                if (Directory.Exists(folder.Path))
                    Apply(agent.Tools, folder.Path, EntryOf(folder.AccountId, _reconciled),
                        !onServer && _reconciled.Tokens.For(folder.AccountId) is { Skill: true });
        }
    }

    private ToolsServer? EntryOf(string accountId, Wanted wanted)
    {
        if (onServer) return ToolsServer.OnServer(cli, wanted.OnServer);

        return wanted.Tokens.For(accountId) is { } token && wanted.Secrets.Of(token.Id) is { } secret
            ? ToolsServer.For(cli, token.Allowed, secret)
            : null;
    }

    /// <param name="skill">The skill is wanted; it goes only where the server's entry is the tray's.</param>
    private void Apply(IToolsConnection connection, string folder, ToolsServer? server, bool skill)
    {
        try
        {
            var changed = connection.Apply(folder, server);
            ApplySkill(connection, folder, skill && server is not null && changed is not null);
            switch (changed)
            {
                case null:
                    logger.LogWarning("agent sessions: {Folder} has an MCP server '{Name}' of its own; it stays", folder,
                        ToolsServer.Name);
                    break;
                case true:
                    logger.LogInformation("agent sessions: {Folder} {Outcome}", folder,
                        server is null ? "without the tray's server" : $"has {server}");
                    break;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            logger.LogWarning("agent sessions: {Folder} was not changed: {Message}", folder, error.Message);
        }
    }

    private void ApplySkill(IToolsConnection connection, string folder, bool wanted)
    {
        switch (ToolsSkill.Apply(Path.Combine(folder, connection.SkillsFolder), wanted))
        {
            case null:
                logger.LogWarning("agent sessions: {Folder} has a skill '{Name}' of its own; it stays", folder,
                    ToolsSkill.Name);
                break;
            case true:
                logger.LogInformation("agent sessions: {Folder} {Outcome}", folder,
                    wanted ? "has the skill of this build" : "without the skill");
                break;
        }
    }

    private Wanted Now()
    {
        var config = state.Config;
        return new Wanted(config.AgentSessions, config.AgentTokens, config.AgentTokenSecrets, string.Join(',',
            state.Accounts.Accounts.Where(account => account.IsLocal).Select(account => $"{account.Agent}:{account.Id}")));
    }

    /// <summary>What the folders depend on: what is allowed and this computer's subscriptions.</summary>
    private sealed record Wanted(AgentSessions OnServer, AgentTokens Tokens, AgentTokenSecrets Secrets, string Subscriptions);
}
