using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class MutagenCliTests
{
    private static readonly MutagenFiles Files =
        new("/home/user/.local/share/AgentsToolkit/mutagen", MutagenRelease.For(HostOs.Linux, Architecture.X64)!);

    private static readonly IReadOnlyDictionary<string, string?> Environment =
        MutagenVariables.For(Files, "/home/user/.local/share/AgentsToolkit/mutagen/ssh", "/home/user/.local/share/AgentsToolkit/ssh/config",
            "/usr/bin/ssh");

    [Fact]
    public void A_session_is_two_way_safe_without_the_user_s_configuration_and_takes_its_ignores_from_a_file()
    {
        using var temp = new TempDir();
        string? written = null;
        var runner = new FakeRunner((spec, _) =>
        {
            written = File.ReadAllText(spec.Arguments[spec.Arguments.ToList().IndexOf("--configuration-file") + 1]);
            return FakeRunner.Ok("Created session sync_x");
        });
        var cli = new MutagenCli(Files, Environment, _ => runner, temp.Path);

        cli.Create(new(SessionNames.For("build-server", "/home/user/Projects/site"),
            SessionNames.Labels("build-server", "site-0a1b2c3d"), "/home/user/Projects/site", "agents-tray-build-server",
            "/home/agents-toolkit/projects/site-0a1b2c3d", [".git", "bin/", "!/.env.example", "a\\{b\\}", "say \"hi\""]));

        var (spec, _) = Assert.Single(runner.Calls);
        Assert.Equal(Files.Executable, spec.FileName);
        Assert.Equal(["sync", "create", "--name"], spec.Arguments.Take(3));
        Assert.Contains("agents-tray-machine=build-server", spec.Arguments);
        Assert.Contains("agents-tray-copy=site-0a1b2c3d", spec.Arguments);
        Assert.Equal(["--mode", "two-way-safe", "--ignore-vcs", "--no-global-configuration"],
            spec.Arguments.SkipWhile(argument => argument != "--mode").Take(4));
        Assert.Equal(["/home/user/Projects/site", "agents-tray-build-server:/home/agents-toolkit/projects/site-0a1b2c3d"],
            spec.Arguments.TakeLast(2));
        Assert.Equal("1", spec.Environment[MutagenVariables.DisableAutostart]);
        Assert.Equal(Files.DataDir, spec.Environment[MutagenVariables.DataDirectory]);
        Assert.Equal(
            "sync:\n  defaults:\n    ignore:\n      vcs: true\n      paths:\n        - \".git\"\n        - \"bin/\"\n" +
            "        - \"!/.env.example\"\n        - \"a\\\\{b\\\\}\"\n        - \"say \\\"hi\\\"\"\n", written);
        Assert.Empty(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public void No_daemon_is_a_daemon_failure_and_another_refusal_says_Mutagen_s_last_lines()
    {
        using var temp = new TempDir();
        var down = new MutagenCli(Files, Environment,
            _ => new FakeRunner((_, _) => FakeRunner.Fail(1,
                "Error: unable to connect to daemon: connection timed out (is the daemon running?)")), temp.Path);
        var refused = new MutagenCli(Files, Environment,
            _ => new FakeRunner((_, _) => new CommandResult(1, "", "Creating session...\rConnecting\n" +
                                                                  "Error: unable to locate requested sessions\n")), temp.Path);

        Assert.Equal(MutagenFailureKind.Daemon, Assert.Throws<MutagenException>(down.List).Kind);
        var error = Assert.Throws<MutagenException>(() => refused.Flush("at-1"));
        Assert.Equal(MutagenFailureKind.Command, error.Kind);
        Assert.Equal("mutagen sync flush: Connecting / Error: unable to locate requested sessions", error.Message);
        Assert.False(down.Answers());
    }

    [Fact]
    public void A_session_is_gone_only_when_the_list_was_read_and_does_not_name_it()
    {
        using var temp = new TempDir();
        MutagenCli Cli(CommandResult list) => new(Files, Environment, _ => new FakeRunner((_, _) => list), temp.Path);

        Assert.True(Cli(FakeRunner.Ok("[{\"name\":\"at-2\",\"status\":\"watching\"}]")).HasNone("at-1"));
        Assert.False(Cli(FakeRunner.Ok("[{\"name\":\"at-1\",\"status\":\"watching\"}]")).HasNone("at-1"));
        Assert.False(Cli(FakeRunner.Fail(1, "Error: unable to connect to daemon: connection timed out")).HasNone("at-1"));
    }

    [Fact]
    public void The_list_is_read_in_machine_form()
    {
        using var temp = new TempDir();
        var runner = new FakeRunner((_, _) => FakeRunner.Ok("[{\"name\":\"at-1\",\"status\":\"watching\"}]"));
        var cli = new MutagenCli(Files, Environment, _ => runner, temp.Path);

        Assert.Equal("at-1", Assert.Single(cli.List()).Name);
        Assert.Equal(["sync", "list", "--template", "{{ json . }}"], runner.Calls[0].Spec.Arguments);
    }

    [Fact]
    public void The_shim_scripts_run_the_system_s_ssh_with_the_tray_s_configuration_never_asking()
    {
        var script = SshShim.Script("/usr/bin/ssh", "/Users/user/Library/Application Support/AgentsToolkit/ssh/config");

        Assert.Equal("#!/bin/sh\n" +
                     "# Agents Toolkit: Mutagen's and git's ssh, through the tray's SSH configuration. Written by the tray.\n" +
                     "exec '/usr/bin/ssh' -F '/Users/user/Library/Application Support/AgentsToolkit/ssh/config' " +
                     "-o BatchMode=yes \"$@\"\n", script);
        Assert.Equal(@"C:\Programs\AgentsToolkit\mutagen-ssh",
            new SshShim(HostOs.Windows, "C:/Programs/AgentsToolkit/agents-toolkit-cli.exe", "unused").Folder.Replace('/', '\\'));
    }

    [Fact]
    public void On_macOS_and_Linux_the_shim_is_written_executable_for_the_user_only()
    {
        if (OperatingSystem.IsWindows()) return;

        using var temp = new TempDir();
        var shim = new SshShim(HostOs.Linux, "/unused/agents-toolkit-cli", temp.Combine("ssh"));

        shim.Ensure("/home/user/.local/share/AgentsToolkit/ssh/config", "/usr/bin/ssh", "/usr/bin/scp");

        Assert.Contains("exec '/usr/bin/scp' -F", File.ReadAllText(temp.Combine("ssh", "scp")));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(shim.Ssh));
    }

    [Fact]
    public void On_Windows_a_missing_shim_is_said_so()
    {
        using var temp = new TempDir();
        var shim = new SshShim(HostOs.Windows, temp.Combine("agents-toolkit-cli.exe"), "unused");

        var error = Assert.Throws<MutagenException>(() => shim.Ensure("config", "ssh.exe", null));

        Assert.Equal(MutagenFailureKind.ShimMissing, error.Kind);
    }
}
