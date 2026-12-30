using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Browsers;
using AgentsToolkit.Core.Services.Launch.Helpers;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Browsers;

public class BrowsersServiceTests
{
    private const string LocalState = """
                                      {"profile": {
                                        "info_cache": {
                                          "Profile 2": {"name": "Work"},
                                          "Default": {"name": "Personal"},
                                          "../escape": {"name": "Bad"},
                                          "Profile 10": {}
                                        }
                                      }}
                                      """;

    /// <summary>A Windows machine in <paramref name="dir" /> with Chrome on PATH and Edge nowhere.</summary>
    private static (BrowsersService Service, List<ProcessStartSpec> Started, string ChromeData) Make(TempDir dir,
        string? failure = null)
    {
        var machine = new Machine(dir.Combine("home"), dir.Combine("local"), dir.Combine("roaming"),
            dir.Combine("programs"));
        var chrome = dir.Write(Path.Combine("bin", "chrome.exe"), "");
        var started = new List<ProcessStartSpec>();
        var launcher = new ProcessLauncher(HostOs.Windows, NullLogger<ProcessLauncher>.Instance, spec =>
        {
            started.Add(spec);
            return failure;
        });
        var service = new BrowsersService(HostOs.Windows, machine, launcher, NullLogger<BrowsersService>.Instance,
            Path.GetDirectoryName(chrome), null, null);
        return (service, started, BrowserLocations.UserDataDir(HostOs.Windows, BrowserKind.Chrome, machine, null));
    }

    [Fact]
    public void Only_an_installed_browser_is_listed_with_its_profiles_the_default_first()
    {
        using var dir = new TempDir();
        var (service, _, chromeData) = Make(dir);
        dir.Write(Path.Combine(chromeData, "Local State"), LocalState);
        Directory.CreateDirectory(Path.Combine(chromeData, "Profile 2", "Extensions",
            BrowserLocations.ClaudeExtensionId));

        var browser = Assert.Single(service.Installed().Browsers);

        Assert.Equal(BrowserKind.Chrome, browser.Browser);
        Assert.Equal(
        [
            new BrowserProfileInfo("Default", "Personal", false),
            new BrowserProfileInfo("Profile 2", "Work", true),
            new BrowserProfileInfo("Profile 10", "Profile 10", false)
        ], browser.Profiles);
    }

    [Fact]
    public void The_browser_s_own_order_is_kept_and_a_missing_or_broken_file_lists_no_profiles()
    {
        using var dir = new TempDir();
        var data = dir.Combine("data");
        dir.Write(Path.Combine("data", "Local State"),
            """{"profile": {"profiles_order": ["Profile 2", "Default", "gone"], "info_cache": {"Default": {}, "Profile 2": {}}}}""");

        Assert.Equal(["Profile 2", "Default"], BrowserProfileReader.Read(data).Select(profile => profile.Folder));
        Assert.Empty(BrowserProfileReader.Read(dir.Combine("none")));
        dir.Write(Path.Combine("data", "Local State"), "{not json");
        Assert.Empty(BrowserProfileReader.Read(data));
    }

    [Fact]
    public void A_profile_opens_in_its_browser_and_a_browser_that_is_not_there_is_refused()
    {
        using var dir = new TempDir();
        var (service, started, _) = Make(dir);

        var opened = service.Open(new BrowserProfile(BrowserKind.Chrome, "Profile 2"));
        var missing = service.Open(new BrowserProfile(BrowserKind.Edge, "Default"));

        Assert.IsType<LaunchOutcome.Started>(opened);
        var spec = Assert.Single(started);
        Assert.EndsWith("chrome.exe", spec.FileName);
        Assert.Equal(["--profile-directory=Profile 2"], spec.Arguments);
        Assert.Equal("Microsoft Edge is not installed.", Assert.IsType<LaunchOutcome.Failed>(missing).Error);
    }

    [Fact]
    public void A_new_profile_takes_a_free_folder_and_opens_the_extension_s_page_for_claude_only()
    {
        using var dir = new TempDir();
        var (service, started, chromeData) = Make(dir);
        dir.Write(Path.Combine(chromeData, "Local State"),
            """{"profile": {"info_cache": {"AgentsToolkit-work": {"name": "Old"}}}}""");
        Directory.CreateDirectory(Path.Combine(chromeData, "AgentsToolkit-work-2"));

        var claude = service.Create(BrowserKind.Chrome, AgentKind.Claude, "work");
        var codex = service.Create(BrowserKind.Chrome, AgentKind.Codex, "team");

        Assert.Equal(new BrowserProfile(BrowserKind.Chrome, "AgentsToolkit-work-3"), claude.Profile);
        Assert.Equal(["--profile-directory=AgentsToolkit-work-3", BrowserLocations.ClaudeExtensionPage],
            started[0].Arguments);
        Assert.Equal(new BrowserProfile(BrowserKind.Chrome, "AgentsToolkit-team"), codex.Profile);
        Assert.Equal(["--profile-directory=AgentsToolkit-team"], started[1].Arguments);
    }

    [Fact]
    public void A_browser_that_does_not_start_makes_no_profile()
    {
        using var dir = new TempDir();
        var (service, _, _) = Make(dir, "no such file");

        var created = service.Create(BrowserKind.Chrome, AgentKind.Claude, "work");

        Assert.Null(created.Profile);
        Assert.Equal("no such file", Assert.IsType<LaunchOutcome.Failed>(created.Outcome).Error);
    }

    [Theory]
    [InlineData(HostOs.MacOS)]
    [InlineData(HostOs.Linux)]
    public void Each_os_has_its_folders_and_command(HostOs os)
    {
        var machine = new Machine("/home/user", "/home/user/.local/share", "/home/user/.config", "/opt");

        var data = BrowserLocations.UserDataDir(os, BrowserKind.Chrome, machine, null);
        var command = BrowserLocations.OpenCommand(os, "/apps/Chrome", "Profile 2", null);

        if (os == HostOs.MacOS)
        {
            Assert.Equal(Path.Combine("/home/user", "Library", "Application Support", "Google", "Chrome"), data);
            Assert.Equal("/usr/bin/open", command.FileName);
            Assert.Equal(["-na", "/apps/Chrome", "--args", "--profile-directory=Profile 2"], command.Arguments);
        }
        else
        {
            Assert.Equal(Path.Combine("/home/user", ".config", "google-chrome"), data);
            Assert.Equal(Path.Combine("/xdg", "microsoft-edge"),
                BrowserLocations.UserDataDir(os, BrowserKind.Edge, machine, "/xdg"));
            Assert.Equal("/apps/Chrome", command.FileName);
        }

        Assert.Throws<ArgumentException>(() => BrowserLocations.OpenCommand(os, "/apps/Chrome", "../x", null));
    }
}
