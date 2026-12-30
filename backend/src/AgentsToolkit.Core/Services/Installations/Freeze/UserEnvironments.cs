using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

public static class UserEnvironments
{
    /// <summary>The user's environment on <paramref name="os" />, or the sandbox's file (<see cref="Machine.UserEnvironmentFile" />).</summary>
    public static IUserEnvironment For(HostOs os, string home)
    {
        if (Machine.Current.UserEnvironmentFile is { } file) return new FileUserEnvironment(file);

        return os switch
        {
            HostOs.Windows => new WindowsUserEnvironment(),
            HostOs.MacOS => new ProfileUserEnvironment(Path.Combine(home, ".zprofile")),
            _ => new EnvironmentDUserEnvironment(Path.Combine(
                Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } config &&
                Path.IsPathFullyQualified(config)
                    ? config
                    : Path.Combine(home, ".config"),
                "environment.d", "agents-tray.conf"))
        };
    }
}