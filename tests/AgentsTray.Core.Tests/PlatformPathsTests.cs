using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Commands;

namespace AgentsTray.Core.Tests;

public class PlatformPathsTests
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
    public void Home_is_home_on_macos_and_linux_and_the_profile_on_windows()
    {
        Assert.Equal("/Users/user", Host.HomeDirectory(HostOs.MacOS, "/Users/user", "/container"));
        Assert.Equal("/container", Host.HomeDirectory(HostOs.Linux, "", "/container"));
        Assert.Equal(@"C:\Users\user", Host.HomeDirectory(HostOs.Windows, "/ignored", @"C:\Users\user"));
        Assert.Equal(';', Host.PathListSeparator(HostOs.Windows));
        Assert.Equal(':', Host.PathListSeparator(HostOs.Linux));
        Assert.Equal(Host.Detect(), Host.Current);
        Assert.False(string.IsNullOrEmpty(Host.HomeDirectory()));
    }

    [Fact]
    public void Inherited_session_variables_are_dropped_only_on_windows()
    {
        string[] names = ["CLAUDECODE", "CLAUDE_CODE_SESSION_ID", "PATH"];

        Assert.Empty(ClaudeCommand.VariablesToDrop(HostOs.MacOS, names));
        Assert.Empty(ClaudeCommand.VariablesToDrop(HostOs.Linux, names));
        if (OperatingSystem.IsWindows())
        {
            Assert.Contains("CLAUDECODE", ClaudeCommand.VariablesToDrop(HostOs.Windows, names));
            Assert.DoesNotContain("PATH", ClaudeCommand.VariablesToDrop(HostOs.Windows, names));
        }
    }
}