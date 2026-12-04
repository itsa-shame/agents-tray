using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Tests.Paths;

public class AppPathsTests
{
    [Fact]
    public void Data_folders_follow_each_os()
    {
        Assert.Equal(Path.Combine(@"C:\Users\user\AppData\Local", "AgentsTray"),
            AppPaths.For(HostOs.Windows, @"C:\Users\user", @"C:\Users\user\AppData\Local", null).DataDir);
        Assert.Equal(Path.Combine("/Users/user", "Library", "Application Support", "AgentsTray"),
            AppPaths.For(HostOs.MacOS, "/Users/user", "/somewhere/else", null).DataDir);
        Assert.Equal(Path.Combine("/home/user", ".local", "share", "AgentsTray"),
            AppPaths.For(HostOs.Linux, "/home/user", null, null).DataDir);
        Assert.Equal(Path.Combine("/data", "AgentsTray"),
            AppPaths.For(HostOs.Linux, "/home/user", null, "/data").DataDir);
        Assert.Equal(Path.Combine("/home/user", ".local", "share", "AgentsTray"),
            AppPaths.For(HostOs.Linux, "/home/user", null, "relative").DataDir);

        var paths = new AppPaths("/d");
        Assert.Equal(Path.Combine("/d", "instance"), paths.InstanceDir);
        Assert.Equal(Path.Combine("/d", "bin"), paths.BinDir);
    }

    [Fact]
    public void App_paths_live_in_local_app_data()
    {
        var paths = AppPaths.Default();

        Assert.EndsWith(AppPaths.FolderName, paths.DataDir, StringComparison.Ordinal);
        Assert.Equal(Path.Combine(paths.DataDir, "status"), paths.StatusDir);
        Assert.Equal(Path.Combine(paths.DataDir, "launches"), paths.LaunchDir);
        Assert.Equal(Path.Combine(paths.DataDir, "config.json"), paths.ConfigFile);
        Assert.Equal(Path.Combine(paths.DataDir, "accounts.json"), paths.AccountsFile);
        Assert.Equal(Path.Combine(paths.DataDir, "agents-tray.db"), paths.DatabaseFile);
        Assert.Equal(Path.Combine(paths.DataDir, "logs"), paths.LogDir);
    }
}