using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>
///     launch_arguments: a flag of a launch configuration, in order by <see cref="Position" />. Part of its
///     <see cref="LaunchConfigEntity" /> (an owned type); the key is a generated id, so the flags of a configuration can
///     be replaced as a whole.
/// </summary>
internal sealed class LaunchArgumentEntity
{
    public int Position { get; set; }

    public required string Flag { get; set; }

    public string? Value { get; set; }

    public LaunchArgument ToLaunchArgument()
    {
        return new LaunchArgument(Flag, Value);
    }

    /// <param name="position">Its place among the configuration's flags.</param>
    public static LaunchArgumentEntity From(LaunchArgument argument, int position)
    {
        return new LaunchArgumentEntity { Position = position, Flag = argument.Flag, Value = argument.Value };
    }
}
