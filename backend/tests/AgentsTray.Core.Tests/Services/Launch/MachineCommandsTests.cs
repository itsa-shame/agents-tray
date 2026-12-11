using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Tests.Services.Launch;

/// <summary>What a server's terminals would run (R4): absolute paths, the server's variables, its home, no terminal.</summary>
public sealed class MachineCommandsTests : IDisposable
{
    private const string Home = "/home/agents-tray";

    private static readonly IReadOnlyDictionary<string, string?> Path =
        new Dictionary<string, string?> { ["PATH"] = Home + "/.local/bin:/usr/bin" };

    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void An_install_switch_and_uninstall_run_the_cli_by_its_path_in_home_with_the_server_s_path()
    {
        var commands = Commands();
        var install = new AgentInstall(AgentKind.Claude, InstallMethod.Native, Home + "/.local/bin/claude", "2.1.3");

        var installed = commands.Install(AgentKind.Codex, InstallMethod.Npm).Spec!;
        var switched = commands.Switch(install, "2.1.4").Spec!;
        var removed = commands.Uninstall(install).Spec!;

        Assert.Equal(Cli, installed.FileName);
        Assert.Equal(["install", "--agent", "codex", "--method", "npm"], installed.Arguments);
        Assert.Equal(["switch", "--agent", "claude", "--install", Home + "/.local/bin/claude", "--to", "2.1.4"],
            switched.Arguments);
        Assert.Equal(["uninstall", "--agent", "claude", "--install", Home + "/.local/bin/claude"], removed.Arguments);
        Assert.All([installed, switched, removed], spec =>
        {
            Assert.Equal(Home, spec.WorkingDirectory);
            Assert.Equal(Path["PATH"], spec.Environment["PATH"]);
        });
    }

    [Fact]
    public void Codex_signs_in_through_its_remote_flow_and_a_missing_agent_is_said()
    {
        var commands = Commands();

        var codex = commands.SignIn(AgentKind.Codex, "codex");
        var refused = new MachineCommands(AgentsService.Default(), () => AgentVersionPrefs.None,
                new TrayCli(HostOs.Linux, CliFile()), Home, Environment(), Path)
            .SignIn(AgentKind.Antigravity, "antigravity");

        Assert.True(codex.Spec is not null || codex.Refusal is LaunchOutcome.AgentNotFound);
        if (codex.Spec is { } spec)
            Assert.Equal(["run", "--agent", "codex", "--sign-in", "--device-auth"], spec.Arguments);
        Assert.True(refused.Spec is not null || refused.Refusal is LaunchOutcome.AgentNotFound);
    }

    [Fact]
    public void A_chosen_install_signs_in_and_a_frozen_antigravity_cli_carries_its_freeze()
    {
        var agy = _dir.Combine("agy");
        File.WriteAllText(agy, "");
        var environment = Environment();
        environment.Set(UpdateFreeze.AgyVariable, "true");
        var commands = new MachineCommands(AgentsService.Default(),
            () => AgentVersionPrefs.None.With(AgentKind.Antigravity, new AgentVersionPref(agy, null)),
            new TrayCli(HostOs.Linux, CliFile()), Home, environment, Path);

        var signIn = commands.SignIn(AgentKind.Antigravity, "work").Spec!;

        Assert.Equal(["run", "--agent", "antigravity", "--account", "work", "--sign-in"], signIn.Arguments);
        Assert.Equal("true", signIn.Environment[UpdateFreeze.AgyVariable]);
        Assert.Equal(Path["PATH"], signIn.Environment["PATH"]);
    }

    [Fact]
    public void Without_the_cli_or_claude_there_is_no_command_but_its_refusal()
    {
        var commands = new MachineCommands(AgentsService.Default(),
            () => AgentVersionPrefs.None.With(AgentKind.Claude, new AgentVersionPref(_dir.Combine("claude"), null)),
            new TrayCli(HostOs.Linux, Home + "/missing/agents-tray-cli"), Home, Environment(), Path);

        Assert.IsType<LaunchOutcome.CliMissing>(commands.Install(AgentKind.Claude, InstallMethod.Native).Refusal);
        Assert.IsType<LaunchOutcome.CliMissing>(commands.SignIn(AgentKind.Codex, "codex").Refusal);
        var token = commands.SetupToken();
        Assert.True(token.Refusal is LaunchOutcome.ClaudeNotFound || token.Spec?.Arguments[0] == "setup-token");
    }

    [Fact]
    public void A_bad_request_is_a_failed_refusal_not_an_exception()
    {
        var install = new AgentInstall(AgentKind.Claude, InstallMethod.Native, "relative/claude", "2.1.3");

        Assert.IsType<LaunchOutcome.Failed>(Commands().Switch(install, "2.1.4").Refusal);
        Assert.IsType<LaunchOutcome.Failed>(Commands().Switch(install with { Executable = Home + "/c" }, "nope").Refusal);
    }

    private string Cli => CliFile();

    private MachineCommands Commands()
    {
        return new MachineCommands(AgentsService.Default(), () => AgentVersionPrefs.None,
            new TrayCli(HostOs.Linux, CliFile()), Home, Environment(), Path);
    }

    /// <summary>A file standing for the CLI (the commands check that it exists).</summary>
    private string CliFile()
    {
        var cli = _dir.Combine("agents-tray-cli");
        if (!File.Exists(cli)) File.WriteAllText(cli, "");
        return cli;
    }

    private FileUserEnvironment Environment()
    {
        return new FileUserEnvironment(_dir.Combine("environment.json"));
    }
}
