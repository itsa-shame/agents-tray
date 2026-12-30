using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Domain.Tests.Config;

public class AppConfigTests
{
    [Fact]
    public void Config_defaults_start_agents_in_the_profile_folder()
    {
        var defaults = AppConfig.Defaults(@"C:\Users\user");

        Assert.Equal(@"C:\Users\user", defaults.DefaultFolder);
        Assert.Null(defaults.PinnedFolder);
        Assert.Null(defaults.LastFolder);
        Assert.Equal(Language.En, defaults.Language);
        Assert.Equal(TerminalTarget.NewWindow, defaults.Terminal);
    }

    [Fact]
    public void Agents_start_in_the_pinned_folder_else_the_last_one_else_home()
    {
        var defaults = AppConfig.Defaults(@"C:\Users\user");
        var used = defaults with { LastFolder = @"D:\Projects\site" };
        var pinned = used with { PinnedFolder = @"D:\Projects\shop" };

        Assert.Equal(@"D:\Projects\site", used.DefaultFolder);
        Assert.Equal(@"D:\Projects\shop", pinned.DefaultFolder);
        Assert.Equal(@"D:\Projects\site", (pinned with { PinnedFolder = null }).DefaultFolder);
    }
}