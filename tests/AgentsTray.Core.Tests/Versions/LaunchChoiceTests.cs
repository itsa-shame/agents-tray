using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Versions;

namespace AgentsTray.Core.Tests.Versions;

public class LaunchChoiceTests
{
    [Fact]
    public void The_chosen_install_is_run_while_it_exists_else_the_located_one()
    {
        using var dir = new TempDir();
        var chosen = dir.Write("codex.cmd", "");
        var config = AppConfig.Defaults(dir.Path) with
        {
            Versions = AgentVersionPrefs.None.With(AgentKind.Codex, new AgentVersionPref(chosen, null))
        };

        Assert.Equal(chosen, LaunchChoice.Executable(AgentKind.Codex, config, _ => "located"));
        File.Delete(chosen);
        Assert.Equal("located", LaunchChoice.Executable(AgentKind.Codex, config, _ => "located"));
        Assert.Equal("located", LaunchChoice.Executable(AgentKind.Claude, config, _ => "located"));
    }

    [Fact]
    public void A_frozen_antigravity_cli_starts_with_its_updater_off()
    {
        var spec = new ProcessStartSpec("agy", [], new Dictionary<string, string?> { ["SSH_CONNECTION"] = "x" }, null);
        var frozen = new Environment(UpdateFreeze.AgyVariable, "true");

        var started = LaunchChoice.WithFreeze(spec, AgentKind.Antigravity, frozen);

        Assert.Equal("true", started.Environment[UpdateFreeze.AgyVariable]);
        Assert.Equal("x", started.Environment["SSH_CONNECTION"]);
        Assert.Same(spec, LaunchChoice.WithFreeze(spec, AgentKind.Antigravity, new Environment("OTHER", "1")));
        Assert.Same(spec, LaunchChoice.WithFreeze(spec, AgentKind.Codex, frozen));
    }

    private sealed class Environment(string name, string value) : IUserEnvironment
    {
        public string Where => "test";

        public string? Get(string asked)
        {
            return asked == name ? value : null;
        }

        public void Set(string asked, string? newValue)
        {
            throw new NotSupportedException();
        }
    }
}