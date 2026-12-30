using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Draft;

namespace AgentsToolkit.Domain.Tests.Config.Browsers;

public class BrowserProfilesTests
{
    private static readonly BrowserProfile Work = new(BrowserKind.Chrome, "Profile 2");

    private static readonly BrowserProfile Team = new(BrowserKind.Edge, "Default");

    [Theory]
    [InlineData("Default", true)]
    [InlineData("Profile 2", true)]
    [InlineData("AgentsToolkit-work", true)]
    [InlineData("", false)]
    [InlineData(" Default", false)]
    [InlineData("..", false)]
    [InlineData("a/b", false)]
    [InlineData(@"a\b", false)]
    [InlineData("C:", false)]
    [InlineData("Profile \"2\"", false)]
    [InlineData("tab\tname", false)]
    public void A_profile_folder_is_one_plain_path_segment(string folder, bool valid)
    {
        Assert.Equal(valid, BrowserProfile.IsFolder(folder));
    }

    [Fact]
    public void A_subscription_s_profile_is_set_replaced_and_cleared_by_its_key()
    {
        var profiles = BrowserProfiles.None.With("work", Work).With("build/main", Team);

        Assert.Equal(Work, profiles.For("work"));
        Assert.Equal(Team, profiles.For("build/main"));
        Assert.Null(profiles.For("main"));
        Assert.Equal(Team, profiles.With("work", Team).For("work"));
        Assert.Null(profiles.With("work", null).For("work"));
        Assert.Equal(["build/main", "work"], profiles.Entries.Select(entry => entry.Key));
        Assert.Equal("build", profiles.Entries.First().MachineId);
    }

    [Fact]
    public void A_bad_key_or_folder_leaves_the_profiles_as_they_are()
    {
        Assert.True(BrowserProfiles.None.With("not a key", Work).IsEmpty);
        Assert.True(BrowserProfiles.None.With("work", Work with { Folder = "../x" }).IsEmpty);
    }

    [Fact]
    public void Profiles_are_compared_by_value_and_a_forgotten_server_takes_its_own_along()
    {
        var profiles = BrowserProfiles.None.With("work", Work).With("build/main", Team);

        Assert.Equal(BrowserProfiles.None.With("build/main", Team).With("work", Work), profiles);
        Assert.Equal(BrowserProfiles.None.With("work", Work), profiles.WithoutMachine("build"));
        Assert.Equal(profiles, BrowserProfiles.Of(profiles.Entries));
    }

    [Fact]
    public void A_drafted_profile_equal_to_the_saved_ones_is_no_change_and_a_new_one_is_saved()
    {
        var saved = new AppConfig(Language.En, @"C:\Users\user", TerminalTarget.NewWindow)
            { Browsers = BrowserProfiles.None.With("work", Work) };
        var same = new SettingsDraft(Browsers: BrowserProfiles.None.With("work", Work));
        var changed = new SettingsDraft(Browsers: BrowserProfiles.None.With("work", Team));

        Assert.True(same.Against(saved, "main").IsEmpty);
        Assert.Equal(changed, changed.Against(saved, "main"));
        Assert.Equal(Team, changed.ApplyTo(saved).Browsers.For("work"));
    }

    [Theory]
    [InlineData("chrome", BrowserKind.Chrome)]
    [InlineData(" Edge ", BrowserKind.Edge)]
    [InlineData("firefox", null)]
    public void A_browser_is_stored_by_its_code(string code, BrowserKind? browser)
    {
        Assert.Equal(browser, BrowserKinds.Parse(code));
        if (browser is { } known) Assert.Equal(known, BrowserKinds.Parse(BrowserKinds.Code(known)));
    }
}
