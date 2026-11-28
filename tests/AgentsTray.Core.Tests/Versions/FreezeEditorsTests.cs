using AgentsTray.Core.Versions;

namespace AgentsTray.Core.Tests.Versions;

public class FreezeEditorsTests
{
    [Fact]
    public void Claude_freeze_adds_disable_autoupdater_to_env_and_keeps_the_rest()
    {
        const string json = """{"statusLine":{"type":"command","command":"x"},"env":{"FOO":"bar"}}""";

        var frozen = ClaudeUpdateSettings.With(json, frozen: true);

        Assert.True(ClaudeUpdateSettings.IsFrozen(frozen));
        Assert.Contains("\"FOO\": \"bar\"", frozen);
        Assert.Contains("\"statusLine\"", frozen);
        Assert.False(ClaudeUpdateSettings.IsFrozen(json));
    }

    [Fact]
    public void Claude_unfreeze_removes_only_its_key_and_an_env_left_empty()
    {
        var frozen = ClaudeUpdateSettings.With("""{"model":"opus"}""", frozen: true);

        var thawed = ClaudeUpdateSettings.With(frozen, frozen: false);

        Assert.False(ClaudeUpdateSettings.IsFrozen(thawed));
        Assert.DoesNotContain("env", thawed);
        Assert.Contains("\"model\": \"opus\"", thawed);
    }

    [Theory]
    [InlineData("""{"env":{"DISABLE_AUTOUPDATER":"1"}}""", true)]
    [InlineData("""{"env":{"DISABLE_AUTOUPDATER":"true"}}""", true)]
    [InlineData("""{"env":{"DISABLE_UPDATES":"1"}}""", true)]
    [InlineData("""{"env":{"DISABLE_AUTOUPDATER":"0"}}""", false)]
    [InlineData("""{"env":{"DISABLE_AUTOUPDATER":""}}""", false)]
    [InlineData("", false)]
    public void Claude_frozen_means_an_updater_switch_set_in_env(string json, bool expected) =>
        Assert.Equal(expected, ClaudeUpdateSettings.IsFrozen(json));

    [Fact]
    public void Claude_settings_that_are_not_an_object_are_refused() =>
        Assert.Throws<FormatException>(() => ClaudeUpdateSettings.With("[1,2]", frozen: true));

    [Fact]
    public void Codex_freeze_sets_the_top_level_key_before_the_first_table()
    {
        const string toml = "model = \"gpt-5\"\n\n[projects.'D:\\Projects\\site']\ntrust_level = \"trusted\"\n";

        var frozen = CodexUpdateConfig.With(toml, frozen: true);

        Assert.True(CodexUpdateConfig.IsFrozen(frozen));
        Assert.Equal("model = \"gpt-5\"\n\ncheck_for_update_on_startup = false\n[projects.'D:\\Projects\\site']\ntrust_level = \"trusted\"\n", frozen);
    }

    [Fact]
    public void Codex_freeze_replaces_an_existing_value_and_unfreeze_removes_it()
    {
        const string toml = "check_for_update_on_startup = true # mine\nmodel = \"o3\"\r\n";

        var frozen = CodexUpdateConfig.With(toml, frozen: true);
        var thawed = CodexUpdateConfig.With(frozen, frozen: false);

        Assert.Equal("check_for_update_on_startup = false\nmodel = \"o3\"\r\n", frozen);
        Assert.Equal("model = \"o3\"\r\n", thawed);
    }

    [Fact]
    public void Codex_key_inside_a_table_does_not_count()
    {
        const string toml = "[profiles.work]\ncheck_for_update_on_startup = false\n";

        Assert.False(CodexUpdateConfig.IsFrozen(toml));
        Assert.True(CodexUpdateConfig.IsFrozen(CodexUpdateConfig.With(toml, frozen: true)));
        Assert.True(CodexUpdateConfig.IsFrozen(CodexUpdateConfig.With("", frozen: true)));
    }

    [Fact]
    public void Codex_daemon_settings_turn_its_updater_off_and_on()
    {
        var off = CodexDaemonSettings.With("""{"other":1}""", frozen: true);

        Assert.True(CodexDaemonSettings.IsFrozen(off));
        Assert.Contains("\"other\": 1", off);
        Assert.False(CodexDaemonSettings.IsFrozen(CodexDaemonSettings.With(off, frozen: false)));
        Assert.DoesNotContain("updater", CodexDaemonSettings.With(off, frozen: false));
        Assert.False(CodexDaemonSettings.IsFrozen(null));
    }

    [Fact]
    public void Environment_d_file_holds_one_line_per_variable()
    {
        var text = EnvironmentFiles.EnvironmentD.With("OTHER=1\n", "AGY_CLI_DISABLE_AUTO_UPDATE", "true");

        Assert.Equal("OTHER=1\nAGY_CLI_DISABLE_AUTO_UPDATE=true\n", text);
        Assert.Equal("true", EnvironmentFiles.EnvironmentD.Get(text, "AGY_CLI_DISABLE_AUTO_UPDATE"));
        Assert.Equal("OTHER=1\n", EnvironmentFiles.EnvironmentD.Without(text, "AGY_CLI_DISABLE_AUTO_UPDATE"));
    }

    [Fact]
    public void Profile_block_is_added_once_marked_and_removed_whole_when_empty()
    {
        const string profile = "eval \"$(/opt/homebrew/bin/brew shellenv)\"\n";

        var with = EnvironmentFiles.Profile.With(profile, "AGY_CLI_DISABLE_AUTO_UPDATE", "true");
        var again = EnvironmentFiles.Profile.With(with, "AGY_CLI_DISABLE_AUTO_UPDATE", "true");
        var without = EnvironmentFiles.Profile.Without(with, "AGY_CLI_DISABLE_AUTO_UPDATE");

        Assert.Equal(
            "eval \"$(/opt/homebrew/bin/brew shellenv)\"\n\n# >>> agents-tray >>>\nexport AGY_CLI_DISABLE_AUTO_UPDATE='true'\n# <<< agents-tray <<<\n",
            with);
        Assert.Equal(with, again);
        Assert.Equal("true", EnvironmentFiles.Profile.Get(with, "AGY_CLI_DISABLE_AUTO_UPDATE"));
        Assert.Equal(profile, without);
        Assert.Null(EnvironmentFiles.Profile.Get(profile, "AGY_CLI_DISABLE_AUTO_UPDATE"));
    }
}
