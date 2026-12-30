using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class UpdateFreezeTests
{
    private static readonly DateTime Noon = new(2026, 11, 28, 12, 0, 0);

    [Fact]
    public void Claude_freeze_writes_settings_after_one_backup_a_day_and_thaws_again()
    {
        using var dir = new TempDir();
        var settings = dir.Write(Path.Combine(".claude", "settings.json"), """{"model":"opus"}""");
        var freeze = Freeze(dir, settings, []);

        freeze.Set(AgentKind.Claude, true);
        freeze.Set(AgentKind.Claude, false);
        freeze.Set(AgentKind.Claude, true);

        Assert.True(freeze.State(AgentKind.Claude).IsFrozen);
        Assert.Equal([settings], freeze.State(AgentKind.Claude).Places);
        Assert.Single(Directory.GetFiles(dir.Combine(".claude"), "settings.json.bak-agents-toolkit-20261128-*"));
    }

    [Fact]
    public void Claude_freeze_creates_the_settings_file_when_there_is_none()
    {
        using var dir = new TempDir();
        var settings = dir.Combine(".claude", "settings.json");
        var freeze = Freeze(dir, settings, []);

        freeze.Set(AgentKind.Claude, true);

        Assert.True(File.Exists(settings));
        Assert.True(freeze.State(AgentKind.Claude).IsFrozen);
    }

    [Fact]
    public void Claude_freeze_covers_every_claude_folder_and_a_new_one_follows_it()
    {
        using var dir = new TempDir();
        var settings = dir.Combine(".claude", "settings.json");
        var team = Directory.CreateDirectory(dir.Combine("data", "claude", "team")).FullName;
        var fresh = Directory.CreateDirectory(dir.Combine("data", "claude", "fresh")).FullName;
        var folders = new List<string> { team };
        var freeze = new UpdateFreeze(settings, () => [], new FakeEnvironment(), () => Noon, () => folders);

        freeze.Set(AgentKind.Claude, true);
        folders.Add(fresh);

        Assert.True(File.Exists(Path.Combine(team, "settings.json")));
        Assert.False(freeze.State(AgentKind.Claude).IsFrozen);

        freeze.Follow(AgentKind.Claude, fresh);

        Assert.True(freeze.State(AgentKind.Claude).IsFrozen);
        Assert.Equal([settings, Path.Combine(team, "settings.json"), Path.Combine(fresh, "settings.json")],
            freeze.State(AgentKind.Claude).Places);

        freeze.Set(AgentKind.Claude, false);
        var thawed = Directory.CreateDirectory(dir.Combine("data", "claude", "thawed")).FullName;
        freeze.Follow(AgentKind.Claude, thawed);

        Assert.False(File.Exists(Path.Combine(thawed, "settings.json")));
    }

    [Fact]
    public void Codex_freeze_covers_every_folder_and_the_daemon_where_it_is_installed()
    {
        using var dir = new TempDir();
        var main = dir.Combine("codex-main");
        var work = dir.Combine("codex-work");
        dir.Write(Path.Combine("codex-main", "config.toml"), "model = \"o3\"\n");
        Directory.CreateDirectory(Path.Combine(main, "packages", "app-server-daemon"));
        Directory.CreateDirectory(work);
        var freeze = Freeze(dir, dir.Combine("settings.json"), [main, work, dir.Combine("gone")]);

        Assert.False(freeze.State(AgentKind.Codex).IsFrozen);
        freeze.Set(AgentKind.Codex, true);

        var state = freeze.State(AgentKind.Codex);
        Assert.True(state.IsFrozen);
        Assert.Equal(
            [
                Path.Combine(main, "config.toml"), Path.Combine(main, "app-server-daemon", "settings.json"),
                Path.Combine(work, "config.toml")
            ],
            state.Places);
        Assert.StartsWith("model = \"o3\"\n", File.ReadAllText(Path.Combine(main, "config.toml")));

        freeze.Set(AgentKind.Codex, false);
        Assert.False(freeze.State(AgentKind.Codex).IsFrozen);
        Assert.Equal("model = \"o3\"\n", File.ReadAllText(Path.Combine(main, "config.toml")));
    }

    [Fact]
    public void Codex_without_any_folder_is_not_frozen()
    {
        using var dir = new TempDir();

        Assert.False(Freeze(dir, dir.Combine("settings.json"), [dir.Combine("none")]).State(AgentKind.Codex).IsFrozen);
    }

    [Fact]
    public void Antigravity_freeze_is_the_user_environment_variable()
    {
        using var dir = new TempDir();
        var environment = new FakeEnvironment();
        var freeze = new UpdateFreeze(dir.Combine("settings.json"), () => [], environment, () => Noon);

        freeze.Set(AgentKind.Antigravity, true);
        Assert.Equal("true", environment.Values[UpdateFreeze.AgyVariable]);
        Assert.True(freeze.State(AgentKind.Antigravity).IsFrozen);
        Assert.Equal(["fake"], freeze.State(AgentKind.Antigravity).Places);

        freeze.Set(AgentKind.Antigravity, false);
        Assert.False(environment.Values.ContainsKey(UpdateFreeze.AgyVariable));
    }

    [Fact]
    public void Profile_and_environment_d_stores_keep_the_variable_in_their_files()
    {
        using var dir = new TempDir();
        var profile = new ProfileUserEnvironment(dir.Write(".zprofile", "export PATH=/x:$PATH\n"));
        var environmentD = new EnvironmentDUserEnvironment(dir.Combine(".config", "environment.d", "agents-tray.conf"));

        profile.Set(UpdateFreeze.AgyVariable, "true");
        environmentD.Set(UpdateFreeze.AgyVariable, "true");

        Assert.Equal("true", profile.Get(UpdateFreeze.AgyVariable));
        Assert.Equal("true", environmentD.Get(UpdateFreeze.AgyVariable));
        environmentD.Set(UpdateFreeze.AgyVariable, null);
        profile.Set(UpdateFreeze.AgyVariable, null);
        Assert.False(File.Exists(environmentD.Where));
        Assert.Equal("export PATH=/x:$PATH\n", File.ReadAllText(profile.Where));
    }

    private static UpdateFreeze Freeze(TempDir dir, string settings, IReadOnlyList<string> codexHomes)
    {
        return new UpdateFreeze(settings, () => codexHomes, new FakeEnvironment(), () => Noon);
    }

    private sealed class FakeEnvironment : IUserEnvironment
    {
        public Dictionary<string, string> Values { get; } = [];

        public string Where => "fake";

        public string? Get(string name)
        {
            return Values.GetValueOrDefault(name);
        }

        public void Set(string name, string? value)
        {
            if (value is null)
                Values.Remove(name);
            else
                Values[name] = value;
        }
    }
}