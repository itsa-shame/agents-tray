using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Installations.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Tests.Services.Installations;

public class LaunchChoiceTests
{
    [Fact]
    public void The_chosen_install_is_run_while_it_exists_else_the_located_one()
    {
        using var dir = new TempDir();
        var chosen = dir.Write("codex.cmd", "");
        var located = dir.Write(Path.Combine("Local", "Programs", "OpenAI", "Codex", "bin", "codex.exe"), "");
        var pref = new AgentVersionPref(chosen, null);
        var agent = new CodexAgent(new CodexPaths(dir.Combine(".codex")),
            new AgentMachine(HostOs.Windows, new LocatorFolders(dir.Path, dir.Combine("Local"), null), null));

        Assert.Equal(chosen, LaunchChoice.Executable(agent, pref));
        File.Delete(chosen);
        Assert.Equal(located, LaunchChoice.Executable(agent, pref));
        Assert.Equal(located, LaunchChoice.Executable(agent, null));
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