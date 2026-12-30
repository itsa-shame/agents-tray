using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;

namespace AgentsToolkit.Core.Services.Settings.Keys;

/// <summary>
///     Where the settings database's key is kept: Windows' DPAPI, macOS's Keychain, Linux's Secret Service, else a file.
///     Only the user's own data folder uses the user's key store; any other folder (a test, a sandbox) has a key file.
/// </summary>
public static class DatabaseKeys
{
    /// <summary>A key store may ask the user to unlock it; past this it counts as not available.</summary>
    private static readonly TimeSpan StoreTime = TimeSpan.FromSeconds(30);

    public static IDatabaseKey For(AppPaths paths)
    {
        return For(paths, Host.Current, new ProcessCommandRunner(StoreTime),
            Machine.Current.Processes is null && paths.DataDir == AppPaths.Default().DataDir);
    }

    internal static IDatabaseKey For(AppPaths paths, HostOs os, ICommandRunner runner, bool isUsers)
    {
        if (OperatingSystem.IsWindows() && os == HostOs.Windows) return new DpapiDatabaseKey(paths.DatabaseKeyFile);

        var file = new FileDatabaseKey(paths.DatabaseKeyFile);
        return (os, isUsers) switch
        {
            (HostOs.MacOS, true) => StoreDatabaseKey.Keychain(runner, file),
            (HostOs.Linux, true) => StoreDatabaseKey.SecretService(runner, file),
            _ => file
        };
    }
}
