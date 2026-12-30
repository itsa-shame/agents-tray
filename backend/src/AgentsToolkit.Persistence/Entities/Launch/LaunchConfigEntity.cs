using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>
///     launch_configs: a named launch configuration of an agent, in the agent's order by <see cref="Position" />; its
///     flags and variables are rows of their own (launch_arguments, launch_variables), read and written with it.
/// </summary>
internal sealed class LaunchConfigEntity : IPositionedEntity
{
    public required string Agent { get; set; }

    public required string ConfigId { get; set; }

    public int Position { get; set; }

    public required string Name { get; set; }

    public List<LaunchArgumentEntity> Arguments { get; set; } = [];

    public List<LaunchVariableEntity> Variables { get; set; } = [];

    /// <summary>
    ///     The configuration; null for an unknown agent, a bad id or no name. A flag or a variable without a name is
    ///     dropped, a long name is cut. Whether it may be used is checked when it is (<see cref="Core.Services.Launch.Configurations.LaunchConfigRules" />).
    /// </summary>
    public AgentLaunchConfig? ToAgentLaunchConfig()
    {
        if (AgentKinds.Parse(Agent) is not { } agent || !LaunchConfigs.IsId(ConfigId) ||
            ValueChecks.Cut(Name, LaunchConfig.MaxNameLength) is not { } name)
            return null;

        var arguments = Arguments
            .Where(argument => argument.Flag.Length > 0)
            .OrderBy(argument => argument.Position)
            .Select(argument => argument.ToLaunchArgument())
            .ToList();
        var environment = Variables
            .Where(variable => variable.Name.Length > 0)
            .OrderBy(variable => variable.Position)
            .Select(variable => variable.ToEnvVariable())
            .ToList();
        return new AgentLaunchConfig(agent, new LaunchConfig(ConfigId, name, arguments, environment));
    }

    public static LaunchConfigEntity From(AgentLaunchConfig launch)
    {
        return new LaunchConfigEntity
        {
            Agent = AgentKinds.Code(launch.Agent),
            ConfigId = launch.Config.Id,
            Name = launch.Config.Name,
            Arguments = launch.Config.Arguments.Select(LaunchArgumentEntity.From).ToList(),
            Variables = launch.Config.Environment.Select(LaunchVariableEntity.From).ToList()
        };
    }
}
