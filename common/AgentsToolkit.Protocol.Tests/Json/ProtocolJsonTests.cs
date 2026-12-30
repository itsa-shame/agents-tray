using System.Text.Json;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Protocol.Tests.Json;

public class ProtocolJsonTests
{
    [Fact]
    public void The_settings_come_back_equal()
    {
        var back = RoundTrip(Samples.Config);

        Assert.Equal(Samples.Config, back);
        Assert.Equal(TileColor.Teal, back.Tiles.For("work").Color);
        Assert.True(back.History.IsHidden("/tmp/scratch"));
        Assert.Equal("plan", back.LaunchConfigs.For(AgentKind.Claude).ChoiceOf("work"));
        Assert.Equal(Samples.Config.LaunchConfigs, back.LaunchConfigs);
    }

    [Fact]
    public void The_subscriptions_come_back_equal()
    {
        var back = RoundTrip(Samples.Accounts);

        Assert.Equal(Samples.Accounts.Accounts, back.Accounts);
        Assert.Equal("work", back.DefaultAccountId);
    }

    [Fact]
    public void A_sessions_snapshot_keeps_every_part()
    {
        var back = RoundTrip(Samples.Sessions);

        Assert.Equal(Samples.Sessions.Sessions, back.Sessions);
        Assert.Equal(AgentKind.Codex, back.Sessions[1].Agent);
        Assert.Equal(Samples.Sessions.Recent, back.Recent);
        Assert.Equal(Samples.Sessions.Usage["main"].Windows, back.Usage["main"].Windows);
        Assert.Equal([AgentKind.Claude, AgentKind.Codex], back.Installed);
        Assert.Equal([AgentKind.Claude], back.SignedIn);
        Assert.Equal(Samples.Sessions.Error, back.Error);
        Assert.Equal(Samples.Sessions.Now, back.Now);
        Assert.Equal(Samples.Sessions.Plans, back.Plans);
        Assert.Equal(Samples.Sessions.Servers[0].Plans, back.Servers[0].Plans);
    }

    [Fact]
    public void A_master_and_a_sync_report_come_back_equal()
    {
        var accounts = RoundTrip(Samples.Accounts.SetMaster("codex-team").Value!);
        var sync = RoundTrip(Samples.Sync);
        var json = JsonSerializer.Serialize(Samples.Sync, ProtocolJson.Options);

        Assert.True(accounts.Find("codex-team")!.IsMaster);
        Assert.False(accounts.Find("main")!.IsMaster);
        Assert.Equal(Samples.Sync.Changes, sync.Changes);
        Assert.Equal(Samples.Sync.BackupFolder, sync.BackupFolder);
        Assert.Contains("\"kind\":\"replaced\"", json);
        Assert.Contains("\"itemKey\":\"claude-rules\"", json);
        Assert.Equal("\"toMaster\"", JsonSerializer.Serialize(SyncDirection.ToMaster, ProtocolJson.Options));
    }

    [Fact]
    public void Installs_feeds_and_freezes_keep_every_part()
    {
        var back = RoundTrip(Samples.Versions);

        Assert.Equal(Samples.Install.KeptVersions, back.For(AgentKind.Claude).Installs[0].KeptVersions);
        Assert.Equal("claude-code", back.For(AgentKind.Claude).Installs[0].PackageId);
        Assert.Equal("1.0.0", back.For(AgentKind.Claude).DaemonVersion);
        Assert.True(back.FreezeOf(AgentKind.Claude).IsFrozen);
        Assert.Equal(Samples.Feed.List.Versions, RoundTrip(Samples.Feed).List.Versions);
    }

    [Fact]
    public void Every_case_of_a_closed_hierarchy_comes_back_as_itself()
    {
        foreach (var plan in Samples.Plans) Assert.Equal(plan.GetType(), RoundTrip(plan).GetType());
        foreach (var outcome in Samples.Outcomes) Assert.Equal(outcome, RoundTrip(outcome));
        foreach (var outcome in Samples.StopOutcomes) Assert.Equal(outcome, RoundTrip(outcome));

        var run = Assert.IsType<SwitchPlan.Run>(RoundTrip(Samples.Plans[0]));
        Assert.Equal(["install", "-g", "x@1"], run.Spec.Arguments);
        Assert.Null(run.Spec.Environment["REMOVED"]);
        Assert.Equal(new SwitchPlan.Unsupported(SwitchBlock.ToolMissing, "npm"), RoundTrip(Samples.Plans[3]));
    }

    [Fact]
    public void The_launch_methods_come_back_equal()
    {
        Assert.Equal(Samples.Config.LaunchMethods, RoundTrip(Samples.Config).LaunchMethods);
        Assert.Equal(Samples.Apps, RoundTrip(Samples.Apps));
        Assert.Equal(Samples.HelperInstall, RoundTrip(Samples.HelperInstall));
        Assert.Equal(Samples.Silence, RoundTrip(Samples.Silence));
        Assert.Equal(Samples.Settled, RoundTrip(Samples.Settled));
        Assert.Equal(Samples.Untyped, RoundTrip(Samples.Untyped));
        Assert.Contains("\"subscriptions\":[{\"agent\":\"claude\",\"accountId\":\"build-server/main\",\"appId\":\"foot\"}," +
                        "{\"agent\":\"claude\",\"accountId\":\"work\",\"appId\":\"vscode\"}",
            JsonSerializer.Serialize(Samples.Config.LaunchMethods, ProtocolJson.Options));
    }

    [Fact]
    public void The_browsers_and_the_subscriptions_profiles_come_back_equal()
    {
        Assert.Equal(Samples.Config.Browsers, RoundTrip(Samples.Config).Browsers);
        Assert.Equal(Samples.Browsers, RoundTrip(Samples.Browsers));
        Assert.Equal(Samples.NewProfile, RoundTrip(Samples.NewProfile));
        Assert.Equal("[{\"accountId\":\"work\",\"profile\":{\"browser\":\"chrome\",\"folder\":\"Profile 2\"}}]",
            JsonSerializer.Serialize(Samples.Config.Browsers, ProtocolJson.Options));
        Assert.Contains("\"hasClaudeExtension\":true", JsonSerializer.Serialize(Samples.Browsers, ProtocolJson.Options));
    }

    [Fact]
    public void Every_case_of_every_hierarchy_has_a_sample()
    {
        Assert.Equal(DomainPolymorphism.CasesOf(typeof(SwitchPlan)).Count, Samples.Plans.Count);
        Assert.Equal(DomainPolymorphism.CasesOf(typeof(LaunchOutcome)).Count, Samples.Outcomes.Count);
        Assert.Equal(DomainPolymorphism.CasesOf(typeof(SessionStopOutcome)).Count, Samples.StopOutcomes.Count);
    }

    /// <summary>The compile-time metadata (ProtocolJsonContext) lists every case: a missing one fails in every process.</summary>
    [Fact]
    public void Every_case_has_compile_time_metadata()
    {
        var cases = DomainPolymorphism.CasesOf(typeof(SwitchPlan))
            .Concat(DomainPolymorphism.CasesOf(typeof(LaunchOutcome)))
            .Concat(DomainPolymorphism.CasesOf(typeof(SessionStopOutcome)));

        Assert.All(cases, type => Assert.NotNull(ProtocolJson.Options.GetTypeInfo(type)));
    }

    [Fact]
    public void A_case_says_its_kind()
    {
        var json = JsonSerializer.Serialize<LaunchOutcome>(new LaunchOutcome.AgentNotFound(AgentKind.Codex, "codex"),
            ProtocolJson.Options);

        Assert.Equal("""{"kind":"agentNotFound","agent":"codex","command":"codex"}""", json);
    }

    [Fact]
    public void The_draft_and_the_requests_come_back_equal()
    {
        Assert.Equal(Samples.Draft, RoundTrip(Samples.Draft));
        var request = new LaunchRequest("/home/user/Projects/site", "work", "11111111-2222-4333-8444-555555555561",
            AgentKind.Codex, true, "plan");
        Assert.Equal(request, RoundTrip(request));
        Assert.Equal(request with { MachineId = Samples.Server }, RoundTrip(request with { MachineId = Samples.Server }));
        var stop = new SessionStop(41_001, 133_000_000_000, Samples.Now, "11111111-2222-4333-8444-555555555551");
        Assert.Equal(stop, RoundTrip(stop));
        Assert.Equal(stop with { MachineId = Samples.Server }, RoundTrip(stop with { MachineId = Samples.Server }));
        Assert.Equal(new SessionsQuery(true, 5, 8), RoundTrip(new SessionsQuery(true, 5, 8)));
        Assert.Equal(new SeedItem("config", "config.toml", false), RoundTrip(new SeedItem("config", "config.toml", false)));
        Assert.Equal(new ScriptFailure(AutomationPermission.Denied, "not allowed"),
            RoundTrip(new ScriptFailure(AutomationPermission.Denied, "not allowed")));
        Assert.Equal(new BackendInfo("/home/user/.local/share/AgentsToolkit", true),
            RoundTrip(new BackendInfo("/home/user/.local/share/AgentsToolkit", true)));
    }

    [Fact]
    public void A_focus_outcome_keeps_its_window()
    {
        Assert.All(Samples.FocusOutcomes, outcome => Assert.Equal(outcome, RoundTrip(outcome)));
        Assert.Equal(["""{"handled":true,"window":2753736}""", """{"handled":false}""",
                """{"handled":false,"localPid":52010}"""],
            Samples.FocusOutcomes.Select(outcome => JsonSerializer.Serialize(outcome, ProtocolJson.Options)));
    }

    [Fact]
    public void The_runner_s_messages_come_back_equal()
    {
        var attach = new RunnerAttach(RunnerProtocol.Version, 52_010, 52_014, AgentKind.Codex, "codex-team",
            "/home/user/Projects/site", [RunnerProtocol.CanFocus, RunnerProtocol.CanStop], Samples.Now, "0.8.0+abc1234",
            "/dev/pts/2");
        var back = RoundTrip(attach);

        Assert.Equal(attach.Can, back.Can);
        Assert.Equal(attach with { Can = back.Can }, back);
        Assert.Contains("\"agent\":\"codex\"", JsonSerializer.Serialize(attach, ProtocolJson.Options),
            StringComparison.Ordinal);
        Assert.Equal(new RunnerWelcome(1, 51_000), RoundTrip(new RunnerWelcome(1, 51_000)));
        Assert.Equal(new RunnerFocusResult(true, 0x2a04c8), RoundTrip(new RunnerFocusResult(true, 0x2a04c8)));
        Assert.Equal(new RunnerFocusResult(false, null), RoundTrip(new RunnerFocusResult(false, null)));
        Assert.Equal(new RunnerStopResult(4, 5), RoundTrip(new RunnerStopResult(4, 5)));
        Assert.Equal("""{"outcome":"notReady"}""",
            JsonSerializer.Serialize(new RunnerTypeResult(RunnerTyping.NotReady), ProtocolJson.Options));
        Assert.Equal(new RunnerTypeResult(RunnerTyping.Folded), RoundTrip(new RunnerTypeResult(RunnerTyping.Folded)));
    }

    [Fact]
    public void An_opened_session_keeps_its_outcomes()
    {
        var opened = new OpenedSession(new LaunchOutcome.Started("0123456789abcdef0123456789abcdef"),
            PromptOutcome.NotTyped, "/data/prompts/a.md");

        Assert.Equal(opened, RoundTrip(opened));
        Assert.Contains("\"prompt\":\"notTyped\"", JsonSerializer.Serialize(opened, ProtocolJson.Options),
            StringComparison.Ordinal);
        Assert.Equal(new OpenedSession(new LaunchOutcome.FolderMissing("/gone")),
            RoundTrip(new OpenedSession(new LaunchOutcome.FolderMissing("/gone"))));
    }

    [Fact]
    public void A_change_of_the_subscriptions_keeps_its_error()
    {
        var failed = RoundTrip(AccountsChange.Fail(AccountError.NameTaken));
        var done = RoundTrip(AccountsChange.Ok(Samples.Accounts));

        Assert.Equal(AccountError.NameTaken, failed.Error);
        Assert.True(done.IsOk);
        Assert.Equal(Samples.Accounts.Accounts, done.Value!.Accounts);
    }

    [Fact]
    public void Computed_properties_and_nulls_stay_off_the_wire()
    {
        var json = JsonSerializer.Serialize(Samples.Sessions.Sessions[1], ProtocolJson.Options);

        Assert.DoesNotContain("working", json, StringComparison.Ordinal);
        Assert.DoesNotContain("folderName", json, StringComparison.Ordinal);
        Assert.DoesNotContain("contextPercent", json, StringComparison.Ordinal);
        Assert.Contains("\"status\":\"waiting\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Machines_come_back_equal_and_this_computer_is_only_its_id_and_name()
    {
        var back = RoundTrip(Samples.Machines);

        Assert.Equal(Samples.Machines, back);
        Assert.True(back[0].IsLocal);
        Assert.Equal("""{"id":"local","name":"workstation"}""",
            JsonSerializer.Serialize(Samples.Machines[0], ProtocolJson.Options));
        Assert.Contains("\"endpoint\":{\"address\":\"203.0.113.10\",\"port\":22,\"user\":\"agents-toolkit\"",
            JsonSerializer.Serialize(Samples.Machines[1], ProtocolJson.Options), StringComparison.Ordinal);
    }

    [Fact]
    public void Protocol_4_names_a_server_s_subscription_by_its_key_in_settings_defaults_and_usage()
    {
        var config = JsonSerializer.Serialize(Samples.Config, ProtocolJson.Options);
        var accounts = JsonSerializer.Serialize(Samples.Accounts, ProtocolJson.Options);
        var sessions = JsonSerializer.Serialize(Samples.Sessions, ProtocolJson.Options);

        Assert.Contains("\"build-server/main\":{\"hidden\":false,\"color\":\"blue\"}", config, StringComparison.Ordinal);
        Assert.Contains("\"accountId\":\"build-server/main\",\"appId\":\"foot\"", config, StringComparison.Ordinal);
        Assert.Contains("\"defaultCodexAccountId\":\"build-server/codex\"", accounts, StringComparison.Ordinal);
        Assert.Contains("\"build-server/codex\":{\"accountId\":\"codex\"", sessions, StringComparison.Ordinal);
        var back = RoundTrip(Samples.Sessions);
        Assert.Equal(JsonSerializer.Serialize(Samples.Sessions.Servers, ProtocolJson.Options),
            JsonSerializer.Serialize(back.Servers, ProtocolJson.Options));
        Assert.Equal("Plus", back.UsageOf(Samples.Accounts.Accounts[^1])!.Plan);
        Assert.Equal("Pro", back.MainPlanOf(Samples.Server));
        Assert.Equal([AgentKind.Claude, AgentKind.Codex], back.InstalledOn(Samples.Server));
        Assert.Equal(Samples.Server, RoundTrip(Samples.Accounts).DefaultFor(AgentKind.Codex).MachineId);
    }

    [Fact]
    public void The_published_state_carries_the_servers_own_settings_and_their_pins()
    {
        var back = RoundTrip(Samples.Published);

        var server = Assert.Single(back.Servers);
        Assert.Equal(Samples.Server, server.MachineId);
        Assert.Equal(Samples.Published.Servers[0].LaunchConfigs, server.LaunchConfigs);
        Assert.Equal(Samples.Server, server.LaunchConfigs.For(AgentKind.Codex).MachineId);
        Assert.Equal("fast", server.LaunchConfigs.For(AgentKind.Codex).ChoiceOf("codex"));
        Assert.Equal(Samples.Published.Servers[0].Versions, server.Versions);
        Assert.True(back.Config.PinnedSessions.Contains(Samples.Server, "11111111-2222-4333-8444-555555555569"));
        Assert.False(back.Config.PinnedSessions.Contains("11111111-2222-4333-8444-555555555569"));
        Assert.DoesNotContain("protectedToken", JsonSerializer.Serialize(Samples.Published, ProtocolJson.Options),
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_launch_command_is_a_command_or_a_refusal()
    {
        Assert.All(Samples.Commands, command => Assert.Equal(
            JsonSerializer.Serialize(command, ProtocolJson.Options),
            JsonSerializer.Serialize(RoundTrip(command), ProtocolJson.Options)));
        Assert.Equal(new LaunchOutcome.CliMissing(Samples.ServerCli), RoundTrip(Samples.Commands[1]).Refusal);
        Assert.Contains("\"refusal\":{\"kind\":\"cliMissing\"",
            JsonSerializer.Serialize(Samples.Commands[1], ProtocolJson.Options), StringComparison.Ordinal);
    }

    [Fact]
    public void A_machine_id_is_written_only_for_another_machine()
    {
        var local = JsonSerializer.Serialize(Samples.Sessions.Sessions[0], ProtocolJson.Options);
        var remote = JsonSerializer.Serialize(Samples.Sessions.Sessions[1], ProtocolJson.Options);
        var back = RoundTrip(Samples.Accounts);

        Assert.DoesNotContain("machineId", local, StringComparison.Ordinal);
        Assert.Contains("\"machineId\":\"build-server\"", remote, StringComparison.Ordinal);
        Assert.Null(back.Accounts[0].MachineId);
        Assert.Equal(Samples.Server, back.Accounts[^1].MachineId);
        Assert.Equal(Samples.Server, RoundTrip(Samples.Versions).Installs[0].Installs[0].MachineId);
        var usage = new AccountUsage("main", [], Samples.Now) { MachineId = Samples.Server };
        Assert.Equal(Samples.Server, RoundTrip(usage).MachineId);
        var configs = AgentLaunchConfigs.None with { MachineId = Samples.Server };
        Assert.Equal(configs, RoundTrip(Samples.Draft with { Launch = LaunchConfigs.None.With(AgentKind.Claude, configs) })
            .Launch!.For(AgentKind.Claude));
    }

    [Fact]
    public void The_settings_keep_their_servers_folder_mappings_and_tokens_texts_off_the_wire()
    {
        var server = Samples.StoredServer;
        var config = Samples.Config with
        {
            Machines = StoredMachines.None.With(server),
            FolderMappings = FolderMappings.None.With(new FolderMapping(server.Id, "/home/user/Projects/site",
                "/home/agents-toolkit/projects/site")),
            AgentTokenSecrets = AgentTokenSecrets.None.For(Samples.Config.AgentTokens),
            AgentSessions = new AgentSessions(true, true)
        };

        var json = JsonSerializer.Serialize(config, ProtocolJson.Options);
        var back = JsonSerializer.Deserialize<AppConfig>(json, ProtocolJson.Options)!;

        Assert.Equal(JsonSerializer.Serialize(Samples.Config, ProtocolJson.Options), json);
        Assert.DoesNotContain(AgentTokenSecrets.Prefix, json, StringComparison.Ordinal);
        Assert.True(back.Machines.IsEmpty);
        Assert.True(back.FolderMappings.IsEmpty);
        Assert.Equal((AgentTokenSecrets.None, AgentSessions.None), (back.AgentTokenSecrets, back.AgentSessions));
        Assert.Equal(Samples.Config, back);
    }

    [Fact]
    public void A_config_read_with_servers_in_it_keeps_none()
    {
        var json = JsonSerializer.Serialize(Samples.Config, ProtocolJson.Options).Replace("\"stopAction\"",
            "\"machines\":[{\"id\":\"lab\",\"name\":\"Lab\"}],\"folderMappings\":[],\"stopAction\"",
            StringComparison.Ordinal);

        var back = JsonSerializer.Deserialize<AppConfig>(json, ProtocolJson.Options)!;

        Assert.Contains("\"machines\"", json, StringComparison.Ordinal);
        Assert.True(back.Machines.IsEmpty);
        Assert.True(back.FolderMappings.IsEmpty);
    }

    [Fact]
    public void Protocol_5_names_the_machines_and_their_refusal()
    {
        // 5: the copy between agents and a new subscription's sources are gone (docs/shared-toolkit/PLAN.md, U6, K12).
        Assert.Equal(5, BackendProtocol.Version);
        Assert.Equal("machines.list", BackendProtocol.MachinesList);
        Assert.Equal("machineUnavailable",
            JsonNamingPolicy.CamelCase.ConvertName(nameof(BackendErrorCode.MachineUnavailable)));
    }

    [Fact]
    public void The_setup_api_s_values_come_back_equal()
    {
        foreach (var offer in Samples.HostKeys) Assert.Equal(offer, RoundTrip(offer));
        Assert.Equal(Samples.PublicKeys, RoundTrip(Samples.PublicKeys));
        foreach (var login in Samples.Logins) Assert.Equal(login, RoundTrip(login));
        Assert.Equal(Samples.Request.Agents, RoundTrip(Samples.Request).Agents);
        Assert.Equal(Samples.Clean, RoundTrip(Samples.Clean));
        foreach (var progress in Samples.Progress) Assert.Equal(progress, RoundTrip(progress));
        Assert.Equal(Samples.Change.Machines, RoundTrip(Samples.Change).Machines);

        var probe = RoundTrip(Samples.Probes[0]);
        Assert.Equal(Samples.Probes[0] with { MissingPackages = probe.MissingPackages, Existing = probe.Existing }, probe);
        Assert.Equal(Samples.Probes[0].MissingPackages, probe.MissingPackages);
        Assert.Equal(Samples.Probes[0].Existing!.PackagesAdded, probe.Existing!.PackagesAdded);
        Assert.Equal(Samples.Probes[1].Failure, RoundTrip(Samples.Probes[1]).Failure);
        Assert.Equal(Samples.RunOutcomes[0].Machine, RoundTrip(Samples.RunOutcomes[0]).Machine);
        Assert.Equal(["libssl3"], RoundTrip(Samples.RunOutcomes[1]).KeptPackages);
        Assert.Equal(Samples.RunOutcomes[2].Failure, RoundTrip(Samples.RunOutcomes[2]).Failure);
    }

    [Fact]
    public void The_setup_api_s_enums_are_camel_case_strings()
    {
        var probe = JsonSerializer.Serialize(Samples.Probes[0], ProtocolJson.Options);
        var progress = JsonSerializer.Serialize(Samples.Progress[3], ProtocolJson.Options);

        Assert.Contains("\"architecture\":\"x64\"", probe, StringComparison.Ordinal);
        Assert.Contains("\"rootAccess\":\"sudoPassword\"", probe, StringComparison.Ordinal);
        Assert.Contains("\"kind\":\"older\"", probe, StringComparison.Ordinal);
        Assert.Contains("\"reason\":\"buildMismatch\"", progress, StringComparison.Ordinal);
        Assert.Contains("\"step\":\"verify\"", progress, StringComparison.Ordinal);
        Assert.Contains("\"state\":\"failed\"", progress, StringComparison.Ordinal);
        Assert.Contains("\"auth\":\"keyFile\"", JsonSerializer.Serialize(Samples.Logins[1], ProtocolJson.Options),
            StringComparison.Ordinal);
        Assert.DoesNotContain("succeeded", JsonSerializer.Serialize(Samples.RunOutcomes[0], ProtocolJson.Options),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_setup_login_never_prints_its_password()
    {
        var text = Samples.Logins[0].ToString();

        Assert.DoesNotContain("correct horse", text, StringComparison.Ordinal);
        Assert.Contains("(hidden)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_setup_methods_and_notifications_are_named_by_the_api()
    {
        Assert.Equal("machines.probe", BackendProtocol.MachinesProbe);
        Assert.Equal("machines.setUp", BackendProtocol.MachinesSetUp);
        Assert.Equal("machines.endSession", BackendProtocol.MachinesEndSession);
        Assert.Equal("machines.rename", BackendProtocol.MachinesRename);
        Assert.Equal("machines.progress", BackendProtocol.MachinesProgress);
        Assert.Equal("machines.changed", BackendProtocol.MachinesChanged);
        Assert.Equal("folders.changed", BackendProtocol.FoldersChanged);
        Assert.Equal("machine.copies.moveRefs", MachineProtocol.CopiesMoveRefs);
    }

    [Fact]
    public void The_folder_mappings_come_back_equal()
    {
        Assert.All(FolderSamples.Folders, folder => Assert.Equal(folder, RoundTrip(folder)));
        Assert.Equal(FolderSamples.Folders, RoundTrip(FolderSamples.Change).Folders);
        Assert.Equal(FolderSource.Server, RoundTrip(FolderSamples.Folders[0]).SyncedFrom);
        Assert.Equal(FolderSamples.Review, RoundTrip(FolderSamples.Review));
        Assert.Equal(FolderSamples.Answers, RoundTrip(FolderSamples.Answers));
        Assert.All(FolderSamples.Resolutions, resolution => Assert.Equal(resolution, RoundTrip(resolution)));
        Assert.Equal(FolderSamples.Setup, RoundTrip(FolderSamples.Setup));
        Assert.All(FolderSamples.Refs, refs => Assert.Equal(refs, RoundTrip(refs)));
        Assert.Equal(FolderSamples.Moves, RoundTrip(FolderSamples.Moves));
        Assert.Equal(FolderSamples.MovesOutcome, RoundTrip(FolderSamples.MovesOutcome));
    }

    [Fact]
    public void Every_case_of_a_mapping_s_outcome_comes_back_as_itself_with_its_kind()
    {
        Assert.Equal(DomainPolymorphism.CasesOf(typeof(FolderMapOutcome)).Count, FolderSamples.MapOutcomes.Count);
        foreach (var outcome in FolderSamples.MapOutcomes) Assert.Equal(outcome, RoundTrip(outcome));
        Assert.StartsWith("{\"kind\":\"refused\"",
            JsonSerializer.Serialize(FolderSamples.MapOutcomes[2], ProtocolJson.Options), StringComparison.Ordinal);
        Assert.StartsWith("{\"kind\":\"folderNotMapped\"",
            JsonSerializer.Serialize<LaunchOutcome>(new LaunchOutcome.FolderNotMapped(FolderSamples.Review),
                ProtocolJson.Options), StringComparison.Ordinal);
    }

    [Fact]
    public void A_server_s_part_of_the_shared_memory_comes_back_equal()
    {
        var linked = new MachineMemory("3.7.5", true, false)
        {
            Archive = "ai-memory-linux-x86_64.tar.gz", Error = "The store does not answer."
        };
        var server = Machine.Server("build-box", "build box", new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null))
            with { Memory = linked };
        IReadOnlyList<MemoryRoute> routes = [new("/home/agents-toolkit/projects/site-0a1b2c3d", "acme-site")];

        Assert.Equal(linked, RoundTrip(linked));
        Assert.Equal(MachineMemory.None, RoundTrip(MachineMemory.None));
        Assert.Equal(linked, RoundTrip(server).Memory);
        Assert.Equal("{\"connected\":false,\"reachable\":false}",
            JsonSerializer.Serialize(MachineMemory.None, ProtocolJson.Options));
        Assert.Equal("[{\"folder\":\"/home/agents-toolkit/projects/site-0a1b2c3d\",\"project\":\"acme-site\"}]",
            JsonSerializer.Serialize(routes, ProtocolJson.Options));
        Assert.Equal(routes, RoundTrip(routes));
        Assert.Equal("machine.memory.connect", MachineProtocol.MemoryConnect);
    }

    [Fact]
    public void The_shared_toolkit_s_facts_come_back_with_their_kinds_in_camel_case()
    {
        var info = new ToolkitInfo
        {
            Enabled = true,
            Counts = [new ToolkitCount(ToolkitKind.Agents, 2)],
            Folders = [new ToolkitFolderInfo("local/work", null, "work") { Failed = 1 }],
            Foreign = ["build-box"],
            Conflicts =
            [
                new ToolkitConflictInfo("skills/review",
                [
                    new ToolkitVariantInfo("0a1b2c3d4e5f6a7b", ["local/main"]) { Text = "Проверяет изменения" },
                    new ToolkitVariantInfo("removed", ["local/work"]) { Kind = ToolkitVariantKind.Removed }
                ]) { Kind = ToolkitKind.Skills, Name = "review" }
            ]
        };
        var preview = new ToolkitPreviewInfo
        {
            Changes =
            [
                new ToolkitFolderChanges("local/codex",
                    [new ToolkitChange(ToolkitKind.Servers, "win", ToolkitChangeKind.Added) { NotHere = NotHereReason.OtherOs }])
            ]
        };

        var json = JsonSerializer.Serialize(info, ProtocolJson.Options);
        var back = RoundTrip(info);
        var previewJson = JsonSerializer.Serialize(preview, ProtocolJson.Options);

        Assert.Contains("{\"kind\":\"agents\",\"count\":2}", json, StringComparison.Ordinal);
        Assert.Contains("\"kind\":\"removed\"", json, StringComparison.Ordinal);
        Assert.Contains("\"change\":\"added\",\"notHere\":\"otherOs\"", previewJson, StringComparison.Ordinal);
        Assert.Equal("Проверяет изменения", back.Conflicts[0].Variants[0].Text);
        Assert.Equal(["local/main"], back.Conflicts[0].Variants[0].Folders);
        Assert.Equal(1, back.Folders[0].Failed);
        Assert.Equal(["build-box"], back.Foreign);
        Assert.Equal("toolkit.mergePreview", BackendProtocol.ToolkitMergePreview);
        Assert.Equal("toolkit.changed", BackendProtocol.ToolkitChanged);
        Assert.Equal("subscriptions.setSharedToolkit", BackendProtocol.SubscriptionsSetSharedToolkit);
    }

    [Fact]
    public void The_toolkit_s_history_comes_back_with_its_causes_changes_and_diff_lines_in_camel_case()
    {
        var record = new ToolkitHistoryRecordInfo("20261118-101500-123-000", Samples.Now, ToolkitHistoryCause.Pass,
            [new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed) { Origins = ["local/main"] }])
        {
            Folders = [new ToolkitHistoryFolder("build-box/main", "Основная") { Machine = "Build box" }]
        };
        var change = new ToolkitChangeInfo(record,
        [
            new ToolkitEntryChangeInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed)
            {
                Texts =
                [
                    new ToolkitTextDiff(ToolkitTextKind.File, "SKILL.md", ToolkitHistoryChange.Changed)
                    {
                        Hunks =
                        [
                            new ToolkitDiffHunk(2, 2,
                            [
                                new ToolkitDiffLine(ToolkitDiffLineKind.Removed, "Прочитай дифф."),
                                new ToolkitDiffLine(ToolkitDiffLineKind.Added, "Прочитай дифф дважды.")
                            ])
                        ]
                    },
                    new ToolkitTextDiff(ToolkitTextKind.HiddenNative, "claude", ToolkitHistoryChange.Changed),
                    new ToolkitTextDiff(ToolkitTextKind.File, "tool.bin", ToolkitHistoryChange.Added)
                    {
                        Binary = true, NewSize = 5
                    }
                ],
                CanRestore = true,
                InUndo = true
            }
        ]) { CanUndo = true };
        var page = new ToolkitHistoryPageInfo([record]) { Next = record.Id };
        var undo = new ToolkitUndoResult(new ToolkitInfo { LastChange = record.Id }) { Left = ["skills/review"] };

        var json = JsonSerializer.Serialize(change, ProtocolJson.Options);
        var back = RoundTrip(change);

        Assert.Contains("\"cause\":\"pass\"", json, StringComparison.Ordinal);
        Assert.Contains("\"kind\":\"hiddenNative\"", json, StringComparison.Ordinal);
        Assert.Contains("{\"kind\":\"removed\",\"text\":", json, StringComparison.Ordinal);
        Assert.DoesNotContain("oldSize", json, StringComparison.Ordinal);
        Assert.Equal("Прочитай дифф дважды.", back.Entries[0].Texts[0].Hunks[0].Lines[1].Text);
        Assert.Equal(5, back.Entries[0].Texts[2].NewSize);
        Assert.Equal("Build box", back.Record.Folders[0].Machine);
        Assert.True(back.CanUndo);
        Assert.Equal(record.Id, RoundTrip(page).Next);
        Assert.Equal(["skills/review"], RoundTrip(undo).Left);
        Assert.Equal(record.Id, RoundTrip(undo).Info.LastChange);
        Assert.Equal("toolkit.clearHistory", BackendProtocol.ToolkitClearHistory);
    }

    [Fact]
    public void The_shared_memory_s_facts_come_back_equal_with_their_states_in_camel_case()
    {
        foreach (var info in new[] { MemorySamples.Downloading, MemorySamples.Running, MemorySamples.Failed })
            Assert.Equal(info, RoundTrip(info));
        var off = JsonSerializer.Serialize(new MemoryInfo("3.7.5"), ProtocolJson.Options);
        var failed = JsonSerializer.Serialize(MemorySamples.Failed, ProtocolJson.Options);

        Assert.Contains("\"state\":\"off\"", off, StringComparison.Ordinal);
        Assert.Contains("\"enabled\":false", off, StringComparison.Ordinal);
        Assert.DoesNotContain("\"url\"", off, StringComparison.Ordinal);
        Assert.Contains("\"state\":\"failed\"", failed, StringComparison.Ordinal);
        Assert.Contains("\"problem\":\"hashMismatch\"", failed, StringComparison.Ordinal);
        Assert.Contains("\"downloadedBytes\":12582912",
            JsonSerializer.Serialize(MemorySamples.Downloading, ProtocolJson.Options), StringComparison.Ordinal);
        Assert.Contains("\"sharedMemory\":true",
            JsonSerializer.Serialize(AppConfig.Defaults("/home/user") with { SharedMemory = true }, ProtocolJson.Options),
            StringComparison.Ordinal);
        Assert.Equal("memory.info", BackendProtocol.MemoryInfo);
        Assert.Equal("memory.setEnabled", BackendProtocol.MemorySetEnabled);
        Assert.Equal("memory.changed", BackendProtocol.MemoryChanged);
    }

    [Fact]
    public void An_import_of_the_agents_own_notes_comes_back_equal()
    {
        // As the client sends them and as the endpoint reads them.
        IReadOnlyCollection<MemoryImportChoice> choices =
            [new(AgentKind.Claude, "acme-site", "feedback"), new(AgentKind.Codex, MemoryImportGroup.AllProjects, "handbook")];
        var groups = JsonSerializer.Serialize(MemorySamples.ImportGroups, ProtocolJson.Options);

        Assert.Equal(MemorySamples.Linked, RoundTrip(MemorySamples.Linked));
        Assert.Equal(MemorySamples.ImportGroups, RoundTrip(MemorySamples.ImportGroups));
        Assert.Equal(choices, JsonSerializer.Deserialize<List<MemoryImportChoice>>(
            JsonSerializer.Serialize(choices, ProtocolJson.Options), ProtocolJson.Options));
        Assert.Equal(MemorySamples.Imported, RoundTrip(MemorySamples.Imported));
        Assert.Contains("{\"agent\":\"claude\",\"project\":\"acme-site\",\"type\":\"feedback\",\"notes\":3,\"new\":2}",
            groups, StringComparison.Ordinal);
        Assert.Contains("{\"agent\":\"codex\",\"project\":\"_global\",\"type\":\"handbook\",\"notes\":1,\"new\":1}",
            groups, StringComparison.Ordinal);
        Assert.DoesNotContain("\"error\"", JsonSerializer.Serialize(new MemoryImportResult(1, 0, 0), ProtocolJson.Options),
            StringComparison.Ordinal);
        Assert.Equal("memory.importPreview", BackendProtocol.MemoryImportPreview);
        Assert.Equal("memory.import", BackendProtocol.MemoryImport);
        Assert.Equal("memory.clear", BackendProtocol.MemoryClear);
    }

    [Fact]
    public void The_memory_browser_s_pages_come_back_equal()
    {
        var pages = JsonSerializer.Serialize(MemorySamples.Pages, ProtocolJson.Options);
        var page = RoundTrip(MemorySamples.Page);

        Assert.Equal(MemorySamples.Pages, RoundTrip(MemorySamples.Pages));
        Assert.Equal(MemorySamples.Page.Body, page.Body);
        Assert.Equal(MemorySamples.Page.Versions, page.Versions);
        Assert.Equal((MemorySamples.Page.VersionId, true), (page.VersionId, page.CanEdit));
        Assert.Equal("\"conflict\"", JsonSerializer.Serialize(MemorySaveOutcome.Conflict, ProtocolJson.Options));
        Assert.Equal("memory.savePage", BackendProtocol.MemorySavePage);
        Assert.Equal(MemorySamples.Diff, RoundTrip(MemorySamples.Diff));
        Assert.Contains("\"changedBy\":{\"kind\":\"agent\",\"machineId\":\"build\"}", pages, StringComparison.Ordinal);
        Assert.Contains("\"addedBy\":{\"kind\":\"import\",\"agent\":\"codex\"}", pages, StringComparison.Ordinal);
        Assert.Contains("{\"kind\":\"gap\",\"text\":\"\"}",
            JsonSerializer.Serialize(MemorySamples.Diff, ProtocolJson.Options), StringComparison.Ordinal);
        Assert.Equal("memory.pages", BackendProtocol.MemoryPages);
        Assert.Equal("memory.page", BackendProtocol.MemoryPage);
        Assert.Equal("memory.pageDiff", BackendProtocol.MemoryPageDiff);
    }

    /// <summary>The settings a client of before the shared memory sends back (no <c>sharedMemory</c>) read as off.</summary>
    [Fact]
    public void Settings_without_the_shared_memory_field_read_as_off()
    {
        var json = JsonSerializer.Serialize(AppConfig.Defaults("/home/user"), ProtocolJson.Options)
            .Replace("\"sharedMemory\":false,", "", StringComparison.Ordinal)
            .Replace(",\"sharedMemory\":false", "", StringComparison.Ordinal);

        Assert.DoesNotContain("sharedMemory", json, StringComparison.Ordinal);
        Assert.False(JsonSerializer.Deserialize<AppConfig>(json, ProtocolJson.Options)!.SharedMemory);
    }

    [Fact]
    public void Mutagen_s_facts_come_back_equal_and_a_stray_session_names_no_mapping()
    {
        var json = JsonSerializer.Serialize(FolderSamples.Mutagen, ProtocolJson.Options);

        Assert.Equal(FolderSamples.Mutagen, RoundTrip(FolderSamples.Mutagen));
        Assert.Equal(new MutagenInfo("0.18.1"), RoundTrip(new MutagenInfo("0.18.1")));
        Assert.Contains("\"daemonRunning\":true", json, StringComparison.Ordinal);
        Assert.Contains("\"lastError\":\"root deleted\"", json, StringComparison.Ordinal);
        Assert.Equal(2, json.Split("\"machineId\"").Length - 1);
        Assert.Equal("folders.mutagen", BackendProtocol.FoldersMutagen);
    }

    [Fact]
    public void A_folder_state_s_marks_write_the_side_in_camel_case()
    {
        var json = JsonSerializer.Serialize(FolderSamples.Folders[0], ProtocolJson.Options);

        Assert.Contains("\"syncedFrom\":\"server\"", json, StringComparison.Ordinal);
        Assert.Contains("\"historyMovedFrom\":\"local\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("syncedAt", JsonSerializer.Serialize(FolderSamples.Folders[1], ProtocolJson.Options),
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_state_writes_its_enums_in_camel_case_and_leaves_out_what_it_lacks()
    {
        var json = JsonSerializer.Serialize(FolderSamples.Folders[3], ProtocolJson.Options);

        Assert.Contains("\"activity\":\"preparing\"", json, StringComparison.Ordinal);
        Assert.Contains("\"preparing\":\"download\"", json, StringComparison.Ordinal);
        Assert.Contains("\"lineEndings\":\"none\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("exchangedAt", json, StringComparison.Ordinal);
    }

    /// <summary>Written, read back, written again: the same JSON, and the value read.</summary>
    private static T RoundTrip<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, ProtocolJson.Options);
        var back = JsonSerializer.Deserialize<T>(json, ProtocolJson.Options)!;
        Assert.Equal(json, JsonSerializer.Serialize(back, ProtocolJson.Options));
        return back;
    }
}
