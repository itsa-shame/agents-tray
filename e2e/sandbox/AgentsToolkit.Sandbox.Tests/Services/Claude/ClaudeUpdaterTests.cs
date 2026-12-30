using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Services.Claude;
using AgentsToolkit.Sandbox.Storage.Claude;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Sandbox.Tests.Services.Claude;

public sealed class ClaudeUpdaterTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-claude-updater-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Theory]
    [InlineData("2.1.0", "2.0.8", true)]
    [InlineData("2.0.10", "2.0.9", true)]
    [InlineData("2.0.8", "2.0.8", false)]
    [InlineData("2.0.5", "2.1.0", false)]
    [InlineData("not a version", "2.0.8", false)]
    public void Only_a_higher_version_is_newer(string candidate, string current, bool newer)
    {
        Assert.Equal(newer, ClaudeUpdater.IsNewer(candidate, current));
    }

    [Theory]
    [InlineData("DISABLE_AUTOUPDATER", "1", false)]
    [InlineData("DISABLE_UPDATES", "1", false)]
    [InlineData("CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC", "1", false)]
    [InlineData("DISABLE_AUTOUPDATER", "0", true)]
    [InlineData("SOMETHING_ELSE", "1", true)]
    public void The_settings_env_switches_the_updater_off(string name, string value, bool enabled)
    {
        var home = new ClaudeHome(Path.Combine(_folder.FullName, ".claude"));
        Directory.CreateDirectory(home.ConfigDir);
        File.WriteAllText(home.SettingsFile, $$$"""{"env": {"{{{name}}}": "{{{value}}}"}}""");

        var updater = new ClaudeUpdater(new ClaudeInstaller(new Cloud(null), _folder.FullName), ClaudeSettings.Read(home),
            NullLogger<ClaudeUpdater>.Instance);

        Assert.Equal(enabled, updater.Enabled);
    }

    [Fact]
    public void Settings_give_their_env_over_the_process_and_plain_values()
    {
        var home = new ClaudeHome(Path.Combine(_folder.FullName, ".claude"));
        Directory.CreateDirectory(home.ConfigDir);
        File.WriteAllText(home.SettingsFile, """{"env": {"PATH": "from-settings"}, "autoUpdatesChannel": "stable"}""");

        var settings = ClaudeSettings.Read(home);

        Assert.Equal("from-settings", settings.Variable("PATH"));
        Assert.Equal("stable", settings.Setting("autoUpdatesChannel"));
        Assert.Null(settings.Setting("missing"));
    }

    [Fact]
    public void Broken_or_missing_settings_read_as_empty()
    {
        var home = new ClaudeHome(Path.Combine(_folder.FullName, ".claude"));
        Assert.Null(ClaudeSettings.Read(home).Setting("autoUpdatesChannel"));

        Directory.CreateDirectory(home.ConfigDir);
        File.WriteAllText(home.SettingsFile, "{ not json");
        Assert.Null(ClaudeSettings.Read(home).Setting("autoUpdatesChannel"));
    }
}
