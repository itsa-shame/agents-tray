using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Platform;

public class HostTests
{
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
}