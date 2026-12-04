using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Services.Installations.Freeze;

public static class UserEnvironments
{
    public static IUserEnvironment For(HostOs os, string home)
    {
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