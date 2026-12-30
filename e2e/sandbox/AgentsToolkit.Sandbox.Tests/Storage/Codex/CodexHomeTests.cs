using AgentsToolkit.Sandbox.Storage.Codex;

namespace AgentsToolkit.Sandbox.Tests.Storage.Codex;

public sealed class CodexHomeTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-codex-home-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void Top_level_settings_are_read_as_strings_or_bare_values_until_the_first_section()
    {
        var home = new CodexHome(_folder.FullName);
        File.WriteAllText(home.ConfigFile, """
                                           # the tray's freeze writes the bare boolean
                                           check_for_update_on_startup = false
                                           chatgpt_base_url = "https://chatgpt.example/backend-api/" # a comment
                                           model = gpt-5.5-codex

                                           [analytics]
                                           enabled = false
                                           """);

        Assert.Equal("false", home.Setting("check_for_update_on_startup"));
        Assert.Equal("https://chatgpt.example/backend-api/", home.Setting("chatgpt_base_url"));
        Assert.Equal("gpt-5.5-codex", home.Setting("model"));
        Assert.Null(home.Setting("enabled"));
        Assert.True(home.IsOff("analytics", "enabled"));
    }

    [Fact]
    public void Without_a_config_there_are_no_settings()
    {
        var home = new CodexHome(_folder.FullName);

        Assert.Null(home.Setting("check_for_update_on_startup"));
        Assert.False(home.IsOff("analytics", "enabled"));
    }
}
