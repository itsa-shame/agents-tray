using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Paths;

public class AppPathsTests
{
    [Fact]
    public void Data_folders_follow_each_os()
    {
        Assert.Equal(Path.Combine(@"C:\Users\user\AppData\Local", "AgentsToolkit"),
            AppPaths.For(HostOs.Windows, @"C:\Users\user", @"C:\Users\user\AppData\Local", null).DataDir);
        Assert.Equal(Path.Combine("/Users/user", "Library", "Application Support", "AgentsToolkit"),
            AppPaths.For(HostOs.MacOS, "/Users/user", "/somewhere/else", null).DataDir);
        Assert.Equal(Path.Combine("/home/user", ".local", "share", "AgentsToolkit"),
            AppPaths.For(HostOs.Linux, "/home/user", null, null).DataDir);
        Assert.Equal(Path.Combine("/data", "AgentsToolkit"),
            AppPaths.For(HostOs.Linux, "/home/user", null, "/data").DataDir);
        Assert.Equal(Path.Combine("/home/user", ".local", "share", "AgentsToolkit"),
            AppPaths.For(HostOs.Linux, "/home/user", null, "relative").DataDir);

        var paths = new AppPaths("/d");
        Assert.Equal(Path.Combine("/d", "instance"), paths.InstanceDir);
        Assert.Equal(Path.Combine("/d", "bin"), paths.BinDir);
    }

    [Fact]
    public void An_older_version_s_folder_is_used_until_there_is_a_new_one()
    {
        using var dir = new TempDir();
        var old = Directory.CreateDirectory(dir.Combine("AgentsTray")).FullName;

        Assert.Equal(old, AppPaths.For(HostOs.Windows, "/home/user", dir.Path, null).DataDir);

        var made = Directory.CreateDirectory(dir.Combine("AgentsToolkit")).FullName;
        Assert.Equal(made, AppPaths.For(HostOs.Windows, "/home/user", dir.Path, null).DataDir);
    }

    [Fact]
    public void App_paths_live_in_local_app_data()
    {
        var paths = AppPaths.Default();

        Assert.Contains(Path.GetFileName(paths.DataDir), new[] { AppPaths.FolderName, AppPaths.OldFolderName });
        Assert.Equal(Path.Combine(paths.DataDir, "status"), paths.StatusDir);
        Assert.Equal(Path.Combine(paths.DataDir, "launches"), paths.LaunchDir);
        Assert.Equal(Path.Combine(paths.DataDir, "config.json"), paths.ConfigFile);
        Assert.Equal(Path.Combine(paths.DataDir, "accounts.json"), paths.AccountsFile);
        Assert.Equal(Path.Combine(paths.DataDir, "settings.db"), paths.DatabaseFile);
        Assert.Equal(Path.Combine(paths.DataDir, "logs"), paths.LogDir);
    }
}