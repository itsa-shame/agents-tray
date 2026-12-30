using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

public class MachineHelpersTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);
    private static readonly SshEndpoint Endpoint = new("203.0.113.10", 22, "agents-toolkit", null);

    private static Machine Server(MachineConnection? connection)
    {
        return Machine.Server("build-box", "build box", Endpoint) with { Connection = connection };
    }

    [Fact]
    public void This_computer_is_always_available_and_has_no_state_or_problem()
    {
        var local = Machine.Local("workstation");

        Assert.True(MachineStates.IsAvailable(local));
        Assert.True(MachineStates.IsAvailable(null));
        Assert.Equal("—", MachineStates.StateText(local, En));
        Assert.Null(MachineStates.ProblemText(local, En, TimeZoneInfo.Utc));
    }

    [Fact]
    public void A_server_s_shared_memory_is_told_in_a_line()
    {
        var server = Server(new MachineConnection(MachineConnectionState.Connected, Now));

        Assert.Equal("—", MachineStates.MemoryText(Machine.Local("workstation"), En));
        Assert.Equal("—", MachineStates.MemoryText(server, En));
        Assert.Equal("not set up", MachineStates.MemoryText(server with { Memory = MachineMemory.None }, En));
        Assert.Equal("not connected",
            MachineStates.MemoryText(server with { Memory = new MachineMemory("3.7.5", false, false) }, En));
        Assert.Equal("linked, but the store does not answer through the connection",
            MachineStates.MemoryText(server with { Memory = new MachineMemory("3.7.5", true, false) }, En));
        Assert.Equal("connected (store 3.7.5)",
            MachineStates.MemoryText(server with { Memory = new MachineMemory("3.7.5", true, true) }, En));
        Assert.Equal("подключена (хранилище 3.7.5)",
            MachineStates.MemoryText(server with { Memory = new MachineMemory("3.7.5", true, true) }, Ru));
        Assert.Equal("not set up. The store's build did not reach the server (exit 255)",
            MachineStates.MemoryText(
                server with { Memory = MachineMemory.None with { Error = "The store's build did not reach the server (exit 255)" } },
                En));
    }

    [Fact]
    public void A_server_is_available_only_while_connected()
    {
        Assert.True(MachineStates.IsAvailable(Server(new MachineConnection(MachineConnectionState.Connected, Now))));
        Assert.False(MachineStates.IsAvailable(Server(new MachineConnection(MachineConnectionState.Connecting, Now))));
        Assert.False(MachineStates.IsAvailable(Server(null)));
        Assert.Equal("not checked yet", MachineStates.StateText(Server(null), En));
        Assert.Equal("подключён",
            MachineStates.StateText(Server(new MachineConnection(MachineConnectionState.Connected, Now)), Ru));
    }

    [Fact]
    public void An_unreachable_server_says_why_what_to_do_and_when_it_is_tried_again()
    {
        var server = Server(new MachineConnection(MachineConnectionState.Unreachable, Now)
        {
            Problem = ServerProblem.Unreachable, RetryAt = Now.AddSeconds(50)
        });

        Assert.Equal("The server does not answer. Check that it runs and that this computer reaches its address and " +
                     "port. (tries again at 12:00:50)", MachineStates.ProblemText(server, En, TimeZoneInfo.Utc));
        Assert.Equal("build box is not connected: unreachable", MachineStates.UnavailableText(server, En));
        Assert.Null(MachineStates.ProblemText(Server(new MachineConnection(MachineConnectionState.Connecting, Now)), En,
            TimeZoneInfo.Utc));
    }

    [Fact]
    public void A_server_of_another_build_names_it_and_asks_for_an_update()
    {
        var server = Server(new MachineConnection(MachineConnectionState.NeedsUpdate, Now) { Build = "0.9.0+old" });

        Assert.True(MachineStates.NeedsUpdate(server));
        Assert.Equal("The server part there is of another build (0.9.0+old). Update it.",
            MachineStates.ProblemText(server, En, TimeZoneInfo.Utc));
    }

    [Theory]
    [InlineData("203.0.113.10", 22, "agents-toolkit@203.0.113.10")]
    [InlineData("server.example", 2222, "agents-toolkit@server.example:2222")]
    [InlineData("2001:db8::1", 22, "agents-toolkit@[2001:db8::1]")]
    public void The_address_reads_as_ssh_names_it(string address, int port, string text)
    {
        Assert.Equal(text, MachineStates.Address(Endpoint with { Address = address, Port = port }));
        Assert.Equal("", MachineStates.Address(null));
    }

    [Fact]
    public void A_probe_lists_the_system_root_space_and_what_setup_installs()
    {
        var probe = new MachineProbe
        {
            OsName = "Ubuntu 26.04 LTS", Cpu = "x86_64", RootAccess = RootAccess.SudoPassword, FreeMegabytes = 48_000,
            MissingPackages = ["tmux", "bubblewrap"]
        };

        var findings = ProbeFindings.Of(probe, [AgentKind.Claude, AgentKind.Codex], En);

        Assert.Equal(
        [
            new ProbeFinding("System:", "Ubuntu 26.04 LTS (x86_64)"),
            new ProbeFinding("Administrator rights:", "sudo with the password"),
            new ProbeFinding("Free in /home:", "50.3 GB"),
            new ProbeFinding("Will install:",
                "packages: tmux, bubblewrap; the tray's server part (account agents-toolkit); Claude, Codex")
        ], findings);
    }

    [Fact]
    public void What_a_probe_could_not_tell_is_left_out()
    {
        Assert.Equal("debian 12", ProbeFindings.SystemText(new MachineProbe { OsId = "debian", OsVersion = "12" }));
        Assert.Equal("aarch64", ProbeFindings.SystemText(new MachineProbe { Cpu = "aarch64" }));
        Assert.Equal("серверная часть трея (учётная запись agents-toolkit)",
            ProbeFindings.InstallText(new MachineProbe(), [], Ru));
        Assert.Single(ProbeFindings.Of(new MachineProbe(), [], En));
    }

    [Theory]
    [InlineData(ExistingInstallKind.Older, ExistingAction.UpdateInPlace)]
    [InlineData(ExistingInstallKind.Current, ExistingAction.SetUpAgain)]
    [InlineData(ExistingInstallKind.Incomplete, ExistingAction.SetUpAgain)]
    [InlineData(ExistingInstallKind.Newer, ExistingAction.CleanOnly)]
    [InlineData(ExistingInstallKind.Foreign, ExistingAction.CleanOnly)]
    [InlineData(ExistingInstallKind.Broken, ExistingAction.CleanOnly)]
    public void Decision_20_updates_this_install_s_part_and_cleans_the_rest(ExistingInstallKind kind,
        ExistingAction action)
    {
        Assert.Equal(action, ExistingInstallChoices.SetUpAction(kind));
    }

    [Fact]
    public void Only_a_part_found_through_a_session_asks_for_a_choice()
    {
        var existing = new ExistingInstall(ExistingInstallKind.Foreign);

        Assert.True(ExistingInstallChoices.AsksForChoice(new MachineProbe { Session = "s", Existing = existing }));
        Assert.False(ExistingInstallChoices.AsksForChoice(new MachineProbe { Existing = existing }));
        Assert.False(ExistingInstallChoices.AsksForChoice(new MachineProbe { Session = "s" }));
    }

    [Fact]
    public void A_newer_part_names_both_builds_and_an_older_one_its_own()
    {
        Assert.Equal("It is of a newer build (0.11.0+new) than this tray (0.10.0+abc). Update this tray, or clean the " +
                     "server to set it up with this build.",
            En.ExistingText(new ExistingInstall(ExistingInstallKind.Newer) { Build = "0.11.0+new" }, "0.10.0+abc"));
        Assert.Contains("(0.9.0+old)",
            Ru.ExistingText(new ExistingInstall(ExistingInstallKind.Older) { Build = "0.9.0+old" }, "0.10.0+abc"));
    }
}
