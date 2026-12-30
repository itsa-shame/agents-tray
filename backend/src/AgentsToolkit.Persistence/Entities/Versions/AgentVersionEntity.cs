using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Persistence.Entities.Versions;

/// <summary>agent_versions: per agent, the install the tray runs and the version its updates were frozen at.</summary>
internal sealed class AgentVersionEntity
{
    public required string Agent { get; set; }

    public string? Install { get; set; }

    public string? Pinned { get; set; }

    /// <summary>The agent's choices; null for an unknown agent. An install that is not a full path, or a bad version, reads as none.</summary>
    public AgentVersionSetting? ToAgentVersionSetting()
    {
        return AgentKinds.Parse(Agent) is { } agent
            ? new AgentVersionSetting(agent,
                new AgentVersionPref(ValueChecks.FullPath(Install), SemanticVersion.Parse(Pinned)?.ToString()))
            : null;
    }

    public static AgentVersionEntity From(AgentVersionSetting setting)
    {
        return new AgentVersionEntity
            { Agent = AgentKinds.Code(setting.Agent), Install = setting.Pref.Install, Pinned = setting.Pref.Pinned };
    }
}
