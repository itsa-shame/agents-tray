using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>
///     launch_variables: an environment variable of a launch configuration, in order by <see cref="Position" />. Part of
///     its <see cref="LaunchConfigEntity" />, keyed like <see cref="LaunchArgumentEntity" />.
/// </summary>
internal sealed class LaunchVariableEntity
{
    public int Position { get; set; }

    public required string Name { get; set; }

    public required string Value { get; set; }

    public EnvVariable ToEnvVariable()
    {
        return new EnvVariable(Name, Value);
    }

    /// <param name="position">Its place among the configuration's variables.</param>
    public static LaunchVariableEntity From(EnvVariable variable, int position)
    {
        return new LaunchVariableEntity { Position = position, Name = variable.Name, Value = variable.Value };
    }
}
