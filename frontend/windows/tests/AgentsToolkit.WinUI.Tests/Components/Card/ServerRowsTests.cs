using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Card;

/// <summary>A server's tile and session rows (docs/remote-agents/ui.md, The card).</summary>
public class ServerRowsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly Texts En = Texts.For(Language.En);

    private static ActiveSession Session(bool detached)
    {
        return new ActiveSession(4317, "abc", "Fix the upload test", SessionStatus.Idle,
            "/home/agents-toolkit/projects/api-2", "main", 12, null, null, "claude", Now, 2)
        {
            MachineId = "build-box", Launch = "0123456789abcdef0123456789abcdef", Detached = detached ? true : null
        };
    }

    [Fact]
    public void New_agent_on_a_server_s_main_codex_that_is_not_signed_in_there_runs_its_sign_in_first()
    {
        var codex = Account.CodexMain(Now) with { MachineId = "build-box" };
        var extra = codex with { Id = "work", Name = "Work", IsMain = false };
        var notYet = Scan();
        var signedIn = Scan(AgentKind.Codex);

        Assert.True(CardRows.SignsInFirst(codex, notYet));
        Assert.False(CardRows.SignsInFirst(codex, signedIn));
        Assert.False(CardRows.SignsInFirst(extra, notYet));
        Assert.False(CardRows.SignsInFirst(codex with { MachineId = null }, notYet with { SignedIn = [AgentKind.Claude] }));
        Assert.False(CardRows.SignsInFirst(Account.Main(Now) with { MachineId = "build-box" }, notYet));

        var row = CardRows.Account(codex, null, null, false, En, Now, false, "build box") with
        {
            SignInFirst = CardRows.SignsInFirst(codex, notYet)
        };
        var request = row.NewAgentRequest("/home/user/Projects/api");
        Assert.True(request.SignIn);
        Assert.Equal(("build-box", AgentKind.Codex), (request.MachineId, request.Agent));
        Assert.False((row with { SignInFirst = false }).NewAgentRequest("/home/user/Projects/api").SignIn);
    }

    private static SessionsSnapshot Scan(params AgentKind[] signedInThere)
    {
        return new SessionsSnapshot([], null, new Dictionary<string, AccountUsage>(), null, [], [], false, Now)
        {
            Servers =
            [
                new ServerScan("build-box", Now) { Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = signedInThere }
            ]
        };
    }

    [Fact]
    public void A_server_s_tile_names_its_machine_after_the_plan_in_its_tooltip_and_its_launch_name()
    {
        var account = Account.Main(Now) with { MachineId = "build-box" };

        var row = CardRows.Account(account, "Max 5x", null, false, En, Now, false, "build box");

        Assert.Equal("Max 5x · build box", row.Plan);
        Assert.Equal("Max 5x", row.PlanName);
        Assert.Equal("Claude · Main · build box", row.LaunchName);
        Assert.Contains("Runs on build box", row.Tooltip, StringComparison.Ordinal);
        Assert.Equal("Main (build box)", row.ListName);
        Assert.True(row.IsServer);
    }

    [Fact]
    public void This_computer_s_tile_is_as_before()
    {
        var row = CardRows.Account(Account.Main(Now), "Pro", null, false, En, Now);

        Assert.Equal("Pro", row.Plan);
        Assert.Equal("Main", row.ListName);
        Assert.DoesNotContain("Runs on", row.Tooltip, StringComparison.Ordinal);
        Assert.False(row.IsServer);
    }

    [Fact]
    public void A_detached_server_session_offers_attach_and_its_mapped_folder_and_names_its_machine_first()
    {
        var folder = new FolderState("build-box", @"D:\Projects\api", "/home/agents-toolkit/projects/api-2", FolderActivity.InStep);

        var row = CardRows.Session(Session(true), En, AccountsState.Initial(Now), folder: folder, machineName: "build box");

        Assert.StartsWith("build box · ", row.Details, StringComparison.Ordinal);
        Assert.Contains("detached", row.Details, StringComparison.Ordinal);
        Assert.True(row.ShowAttach);
        Assert.False(row.ShowFocus);
        Assert.Equal(@"D:\Projects\api", row.FolderToOpen);
        Assert.False(row.HasConflicts);
        Assert.False((row with { Attaching = true }).ShowAttach);
    }

    [Fact]
    public void Detached_stays_last_also_after_the_subscription_s_name_of_an_agent_with_several()
    {
        var accounts = AccountsState.Initial(Now).WithServer("build-box", [Account.Main(Now)]);

        var row = CardRows.Session(Session(true), En, accounts, machineName: "build box");

        Assert.EndsWith(" · api-2 · Main · detached", row.Details, StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_in_conflict_is_said_right_after_the_server_where_a_narrow_card_still_shows_it()
    {
        var conflict = new FolderConflict("README.md", FolderConflictKind.BothChanged,
            new FolderSide(FolderEntryKind.File), new FolderSide(FolderEntryKind.File));
        var folder = new FolderState("build-box", @"D:\Projects\api", "/home/agents-toolkit/projects/api-2",
            FolderActivity.InStep) { Conflicts = [conflict] };

        var row = CardRows.Session(Session(true), En, AccountsState.Initial(Now), folder: folder, machineName: "build box");

        Assert.StartsWith("build box · files: conflicts · ", row.Details, StringComparison.Ordinal);
        Assert.True(row.HasConflicts);
    }

    [Fact]
    public void A_finished_server_session_names_its_server_and_resumes_through_the_local_folder_its_copy_is_of()
    {
        var mapped = new FolderState("build-box", @"D:\Projects\api", "/home/agents-toolkit/projects/api-2",
            FolderActivity.InStep);
        var machine = new Machine("build-box", "build box");
        var places = new RecentPlaces([mapped], [machine]);
        var recent = new RecentSession("11111111-2222-4333-8444-555555555555", "Fix the build",
            "/home/agents-toolkit/projects/api-2", Now.AddHours(-1)) { MachineId = "build-box" };
        var local = recent with { MachineId = null, Cwd = @"D:\Projects\site" };

        var row = CardRows.Recent(recent, En, Now, places: places);
        var unmapped = CardRows.Recent(recent, En, Now, places: RecentPlaces.None with { Machines = [machine] });
        var here = CardRows.Recent(local, En, Now, places: places);

        Assert.StartsWith("build box · api · ", row.Details, StringComparison.Ordinal);
        Assert.Equal(@"D:\Projects\api", row.ResumeFolder);
        Assert.Null(unmapped.ResumeFolder);
        Assert.StartsWith("api-2 · ", unmapped.Details[("build box · ".Length)..], StringComparison.Ordinal);
        Assert.Equal(@"D:\Projects\site", here.ResumeFolder);
        Assert.StartsWith("site · ", here.Details, StringComparison.Ordinal);
    }

    [Fact]
    public void An_attached_server_session_goes_to_its_terminal_and_without_a_mapping_has_no_folder()
    {
        var row = CardRows.Session(Session(false), En, AccountsState.Initial(Now), machineName: "build box");

        Assert.True(row.ShowFocus);
        Assert.False(row.ShowAttach);
        Assert.False(row.CanOpenFolder);
    }
}
