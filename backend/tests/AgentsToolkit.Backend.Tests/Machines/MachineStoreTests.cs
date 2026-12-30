using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Tests.Machines;

public sealed class MachineStoreTests
{
    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null), "0.10.0+1111111");

    private readonly AppState _state = new(new AppPaths("/home/user/.local/share/AgentsToolkit"),
        AppConfig.Defaults("/home/user"), AccountsState.Initial(DateTimeOffset.UnixEpoch), new UnsavedSettingsStore());

    [Fact]
    public void A_stored_server_is_told_to_the_clients_with_the_whole_list_and_other_changes_are_not()
    {
        var store = new MachineStore(_state, NullLogger<MachineStore>.Instance);
        var watch = new MachinesWatch(_state, () => [ServerMachine.Local("workstation"), .. _state.Config.Machines.Items]);
        var changes = new List<MachinesChange>();
        var api = new MachinesApi("workstation", () => _state.Config.Machines, null, watch);
        api.Changed += (_, change) => changes.Add(change);

        store.Save(Build);
        _state.UpdateConfig(_state.Config with { Language = Language.Ru });
        store.Save(Build);

        var change = Assert.Single(changes);
        Assert.Equal([ServerMachine.Local("workstation"), Build], change.Machines);
    }

    [Fact]
    public void A_forgotten_server_takes_its_folder_mappings_with_it()
    {
        var store = new MachineStore(_state, NullLogger<MachineStore>.Instance);
        store.Save(Build);
        _state.UpdateConfig(_state.Config with
        {
            FolderMappings = new FolderMappings([new FolderMapping("build", "/home/user/Projects/site", "projects/site-1")])
        });

        Assert.True(store.Remove("build"));
        Assert.False(store.Remove("build"));
        Assert.True(_state.Config.Machines.IsEmpty);
        Assert.True(_state.Config.FolderMappings.IsEmpty);
    }

    [Fact]
    public void A_forgotten_server_takes_the_local_choices_about_it_and_leaves_this_computer_s()
    {
        var store = new MachineStore(_state, NullLogger<MachineStore>.Instance);
        store.Save(Build);
        var pin = new PinnedSession("11111111-2222-4333-8444-555555555555", AgentKind.Codex, null, "Fix", "/home/user/site",
            DateTimeOffset.UnixEpoch);
        _state.UpdateConfig(_state.Config with
        {
            Tiles = TileLooks.None.With("build/main", new TileLook(true)).With("main", new TileLook(true)),
            LaunchMethods = LaunchMethods.None.WithSubscription(AgentKind.Claude, "build/main", "kitty")
                .WithSubscription(AgentKind.Claude, "main", "foot"),
            PinnedSessions = PinnedSessions.None.Pin(pin).Pin(pin with { MachineId = "build" })
        });
        _state.UpdateAccounts(_state.Accounts.SetDefaultTo(new Account("main", "Main", true,
            DateTimeOffset.UnixEpoch) { MachineId = "build" }).Value!);

        store.Remove("build");

        Assert.Equal(["main"], _state.Config.Tiles.Entries.Select(entry => entry.Key));
        Assert.Equal("foot", _state.Config.LaunchMethods.ForSubscription(AgentKind.Claude, "main"));
        Assert.Null(_state.Config.LaunchMethods.ChoiceOf(AgentKind.Claude, "build/main"));
        Assert.Equal([null], _state.Config.PinnedSessions.Items.Select(item => item.MachineId));
        Assert.Equal(AccountsState.MainId, _state.Accounts.DefaultAccountId);
    }

    [Theory]
    [InlineData(ServerProblem.OtherBuild, SetupFailureReason.BuildMismatch)]
    [InlineData(ServerProblem.OtherProtocol, SetupFailureReason.BuildMismatch)]
    [InlineData(ServerProblem.AuthenticationFailed, SetupFailureReason.AuthenticationFailed)]
    [InlineData(ServerProblem.NotInstalled, SetupFailureReason.VerifyFailed)]
    [InlineData(ServerProblem.HostKeyChanged, SetupFailureReason.HostKeyChanged)]
    public void A_check_s_connection_problem_is_the_setup_s_reason(ServerProblem problem, SetupFailureReason reason)
    {
        Assert.Equal(reason, ServerVerifier.ReasonOf(problem));
    }

    [Fact]
    public async Task Without_the_setup_service_every_setup_call_is_unsupported()
    {
        var api = new MachinesApi("workstation", () => StoredMachines.None, null, null);

        var refused = await Assert.ThrowsAsync<BackendException>(() => api.CleanAsync("run-1", "build", null, CleanData.Everything));

        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
        Assert.Single(await api.ListAsync());
    }

    [Fact]
    public void A_setup_failure_names_its_reason_step_and_detail()
    {
        var failure = SetupFailedException.Of(SetupFailureReason.Busy, SetupStep.Clean, "machine:build").Failure;

        Assert.Equal(new SetupFailure(SetupFailureReason.Busy, "machine:build") { Step = SetupStep.Clean }, failure);
    }
}
