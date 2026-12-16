using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Machines;
using AgentsTray.Domain.Sessions;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Components.Machines.ViewModels;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Subscriptions.Models;
using AgentsTray.WinUI.Components.Subscriptions.ViewModels;
using AgentsTray.WinUI.Resources;
using AgentsTray.WinUI.Tests.Components.Machines;

namespace AgentsTray.WinUI.Tests.Components.Subscriptions;

public class AddSubscriptionViewModelTests
{
    private const string Build = "build-box";
    private const string Lab = "lab";

    private static readonly Texts En = Texts.For(Language.En);
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeSubscriptionActions _actions = new();
    private readonly FakeMachineActions _machines = new();
    private string _box = "";

    private AddSubscriptionViewModel Wizard(AgentKind agent, MachineFacts facts)
    {
        var wizard = new AddSubscriptionViewModel(agent, _actions, En, embedding =>
        {
            var form = new AddMachineViewModel(_machines, En, [AgentKind.Claude], embedding)
                { Address = "203.0.113.10", Login = "admin" };
            form.AttachPassword(() => _box, () => _box = "");
            return form;
        });
        wizard.Show(facts);
        return wizard;
    }

    [Fact]
    public void The_machine_step_offers_this_computer_the_servers_and_a_new_one_saying_where_the_agent_is()
    {
        var wizard = Wizard(AgentKind.Codex, Facts(here: [AgentKind.Claude]));

        Assert.Equal(["add-subscription-machine:local", "add-subscription-machine:" + Build,
            "add-subscription-machine:" + Lab, "add-subscription-new-server"], wizard.MachineOptions.Select(o => o.Id));
        var local = wizard.MachineOptions[0];
        Assert.Equal("This computer (host)", local.Text);
        Assert.Equal("Codex is not installed: the next step installs it", local.Detail);
        Assert.Equal("admin@203.0.113.10 · Codex is installed", wizard.MachineOptions[1].Detail);
        Assert.False(wizard.MachineOptions[2].IsEnabled);
        Assert.Contains("lab is not connected", wizard.MachineOptions[2].Detail);
        // The first machine that has the agent is chosen until the person picks one.
        Assert.True(wizard.MachineOptions[1].IsChecked);
    }

    [Fact]
    public void The_header_shows_the_path_the_choice_takes()
    {
        var wizard = Wizard(AgentKind.Codex, Facts(here: [AgentKind.Claude]));
        Assert.Equal([AddSubscriptionStep.Machine, AddSubscriptionStep.Subscription], Path(wizard));

        Choose(wizard, MachineIds.Local);
        Assert.Equal([AddSubscriptionStep.Machine, AddSubscriptionStep.Agent, AddSubscriptionStep.Subscription],
            Path(wizard));

        Choose(wizard, MachineOption.NewServer);
        Assert.Equal(7, wizard.Steps.Count);
        Assert.Equal("add-subscription-step:Machine", wizard.Steps.Single(step => step.IsCurrent).Id);

        // A server that is not connected cannot be chosen.
        Choose(wizard, Lab);
        Assert.True(wizard.MachineOptions.Single(o => o.Value == MachineOption.NewServer).IsChecked);
    }

    [Fact]
    public void Claude_starts_with_a_folder_of_its_own_from_the_master_skills_ticked_and_signs_in()
    {
        var wizard = Wizard(AgentKind.Claude, Facts());
        var closed = false;
        wizard.CloseRequested += (_, _) => closed = true;
        Choose(wizard, MachineIds.Local);
        wizard.NextCommand.Execute(null);

        Assert.True(wizard.ShowFolderForm);
        Assert.Contains("Main", wizard.Folder.CopyField);
        Assert.Equal([false, true], wizard.Folder.Choices.Select(choice => choice.IsChecked));
        wizard.Folder.Name = "Team";
        wizard.AddCommand.Execute(null);

        Assert.Equal([(null, AgentKind.Claude, "Team", 1)], _actions.Folders);
        // This computer's subscription goes on to its browser profile; closing skips it.
        Assert.True(wizard.ShowBrowserForm);
        Assert.False(closed);
        wizard.CloseCommand.Execute(null);
        Assert.True(closed);
        Assert.Empty(_actions.BrowserProfiles);
    }

    [Fact]
    public void A_subscription_added_here_chooses_its_browser_profile_and_done_saves_it()
    {
        var wizard = Wizard(AgentKind.Claude, Facts());
        var closed = false;
        wizard.CloseRequested += (_, _) => closed = true;
        Choose(wizard, MachineIds.Local);
        wizard.NextCommand.Execute(null);
        wizard.Folder.Name = "Team";
        wizard.AddCommand.Execute(null);

        Assert.True(wizard.ShowBrowserForm && wizard.ShowAddButton);
        Assert.False(wizard.CanGoBack);
        Assert.Equal(En.BrowserStepDone, wizard.AddText);
        Assert.Equal(En.Close, wizard.CloseText);
        Assert.Contains("Team", wizard.BrowserIntro);
        Assert.Contains("CLAUDE_CODE_ENABLE_CFC", wizard.BrowserHelp);
        Assert.Equal(["", "chrome/Default", "chrome/Profile 2"], wizard.BrowserOptions.Select(option => option.Value));
        Assert.EndsWith("Claude in Chrome", wizard.BrowserOptions[2].Text);
        wizard.ChooseBrowserProfileCommand.Execute("chrome/Profile 2");
        Assert.Equal("chrome/Profile 2", wizard.SelectedBrowserOption);
        wizard.AddCommand.Execute(null);

        Assert.Equal([(AgentKind.Claude, "Team", new BrowserProfile(BrowserKind.Chrome, "Profile 2"))],
            _actions.BrowserProfiles);
        Assert.True(closed);
    }

    [Fact]
    public void New_profile_is_made_in_the_browser_and_chosen_for_the_subscription()
    {
        var wizard = Wizard(AgentKind.Claude, Facts());
        Choose(wizard, MachineIds.Local);
        wizard.NextCommand.Execute(null);
        wizard.Folder.Name = "Team";
        wizard.AddCommand.Execute(null);

        wizard.NewBrowserProfileCommand.Execute(null);

        Assert.Equal([(BrowserKind.Chrome, AgentKind.Claude, "team")], _actions.Created);
        Assert.Equal("chrome/AgentsTray-team", wizard.SelectedBrowserOption);
    }

    [Fact]
    public void Codex_not_signed_in_there_signs_its_main_subscription_in_and_waits_for_the_scan_to_see_it()
    {
        var wizard = Wizard(AgentKind.Codex, Facts(serverSignedIn: [AgentKind.Claude]));
        Choose(wizard, Build);
        wizard.NextCommand.Execute(null);

        Assert.True(wizard.ShowSignIn);
        Assert.False(wizard.ShowAddButton);
        Assert.Contains("not signed in on build box", wizard.SignInIntro);
        wizard.SignInCommand.Execute(null);
        Assert.Equal([(Build, AgentKind.Codex)], _actions.SignIns);
        Assert.Equal(En.WaitingForSignIn, wizard.BusyText);
        Assert.Equal(En.Cancel, wizard.CloseText);

        wizard.Show(Facts(serverSignedIn: [AgentKind.Claude, AgentKind.Codex]));

        Assert.True(wizard.SignedIn);
        Assert.Equal("Codex is signed in on build box.", wizard.DoneText);
        Assert.Equal(En.Close, wizard.CloseText);
        Assert.False(wizard.IsBusy);
        Assert.False(wizard.CanSignIn);
    }

    [Fact]
    public void A_name_typed_for_the_main_subscription_is_given_before_the_sign_in_and_a_refusal_stops_it()
    {
        var wizard = Wizard(AgentKind.Codex, Facts(serverSignedIn: [AgentKind.Claude]));
        Choose(wizard, Build);
        wizard.NextCommand.Execute(null);
        Assert.Equal("Main", wizard.SignInNameHint);

        // Left empty: the name stays, the sign-in starts.
        wizard.SignInCommand.Execute(null);
        Assert.Empty(_actions.Renames);
        Assert.Single(_actions.SignIns);

        _actions.RenameError = En.ErrNameTaken;
        wizard.SignInName = " Work ";
        wizard.SignInCommand.Execute(null);
        Assert.Equal([(Build, AgentKind.Codex, "Work")], _actions.Renames);
        Assert.Equal(En.ErrNameTaken, wizard.SignInError);
        Assert.Single(_actions.SignIns);

        _actions.RenameError = null;
        wizard.SignInName = "Work 2";
        Assert.False(wizard.HasSignInError);
        wizard.SignInCommand.Execute(null);
        Assert.Equal("Work 2", _actions.Renames[^1].Name);
        Assert.Equal(2, _actions.SignIns.Count);
    }

    [Fact]
    public void Codex_signed_in_there_adds_another_subscription_with_a_folder_of_its_own()
    {
        var wizard = Wizard(AgentKind.Codex, Facts());
        Choose(wizard, Build);
        wizard.NextCommand.Execute(null);

        Assert.True(wizard.ShowFolderForm);
        Assert.Equal(En.CodexAddButton, wizard.AddText);
        Assert.Equal(2, wizard.Folder.Choices.Count);
        var closed = false;
        wizard.CloseRequested += (_, _) => closed = true;
        wizard.Folder.Name = "Second";
        wizard.AddCommand.Execute(null);

        Assert.Equal([(Build, AgentKind.Codex, "Second", 1)], _actions.Folders);
        // A server's subscription: no browser profile here, the window closes.
        Assert.False(wizard.ShowBrowserForm);
        Assert.True(closed);
    }

    [Fact]
    public void A_new_subscription_takes_skills_rules_and_servers_from_the_subscriptions_ticked_and_shows_what_first()
    {
        _actions.Preview = new TransferAnswer(new TransferReport(
        [
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "team"),
            new TransferChange(TransferKind.Rules, "api", SyncChangeKind.Added, "main")
                { Notes = [new TransferNote(TransferNoteKind.ScopeLost)] },
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "main")
                { Skipped = true, Notes = [new TransferNote(TransferNoteKind.Shadowed, "team")] }
        ], null), null);
        var wizard = Wizard(AgentKind.Codex, Facts());
        Choose(wizard, MachineIds.Local);
        wizard.NextCommand.Execute(null);

        Assert.Equal(["Main (Claude)", "Main (Codex)", "Team (Codex)"],
            wizard.Folder.Sources.Select(source => source.Text));
        Assert.All(wizard.Folder.Sources, source => Assert.False(source.IsChecked));
        Assert.False(wizard.Folder.HasSourcesPreview);
        Assert.True(wizard.Folder.ShowMemory);
        Assert.True(wizard.Folder.ConnectMemory);

        wizard.Folder.Sources[2].ToggleCommand.Execute(null);
        wizard.Folder.Sources[0].ToggleCommand.Execute(null);

        var asked = _actions.Previews[^1];
        Assert.Equal((null, null, AgentKind.Codex), (asked.Machine, asked.Id, asked.Agent));
        Assert.Equal(["main", "team"], asked.Sources);
        Assert.Equal([TransferKind.Skills, TransferKind.Rules, TransferKind.Servers], asked.Kinds);
        Assert.Equal(string.Join(Environment.NewLine,
            $"{En.SyncAdded} · {Texts.Fill(En.TransferFrom, Texts.Fill(En.TransferEntrySkill, "review"), "Team (Codex)")}",
            $"{En.SyncAdded} · {Texts.Fill(En.TransferFrom, Texts.Fill(En.TransferEntryRule, "api"), "Main (Claude)")}",
            "    " + Texts.Fill(En.TransferNoteScopeLost, "Codex"),
            $"{En.TransferSkipped} · {Texts.Fill(En.TransferFrom, Texts.Fill(En.TransferEntrySkill, "review"), "Main (Claude)")}",
            "    " + Texts.Fill(En.TransferNoteShadowed, "Team (Codex)")), wizard.Folder.SourcesPreview);

        wizard.Folder.ToggleMemoryCommand.Execute(null);
        wizard.Folder.Name = "Second";
        wizard.AddCommand.Execute(null);

        var added = Assert.Single(_actions.FolderSources);
        Assert.Equal(["main", "team"], added.Sources);
        Assert.False(added.SharedMemory);
    }

    [Fact]
    public void A_server_s_new_subscription_has_no_memory_switch_and_sources_that_copy_nothing_say_so()
    {
        var wizard = Wizard(AgentKind.Codex, Facts());
        Choose(wizard, Build);
        wizard.NextCommand.Execute(null);

        wizard.Folder.Sources[0].ToggleCommand.Execute(null);

        Assert.False(wizard.Folder.ShowMemory);
        Assert.Equal(Build, _actions.Previews[^1].Machine);
        Assert.True(wizard.Folder.ShowSourcesNothing);
        Assert.False(wizard.Folder.HasSourcesPreview);
        wizard.Folder.Sources[0].ToggleCommand.Execute(null);
        Assert.False(wizard.Folder.ShowSourcesNothing);
    }

    [Fact]
    public void A_missing_agent_is_installed_with_the_recommended_method_then_the_window_goes_on_once_it_is_found()
    {
        var wizard = Wizard(AgentKind.Codex, Facts(here: [AgentKind.Claude]));
        Choose(wizard, MachineIds.Local);
        wizard.NextCommand.Execute(null);

        Assert.Equal(AddSubscriptionStep.Agent, wizard.Step);
        Assert.Equal(["add-subscription-method:Native", "add-subscription-method:Npm"],
            wizard.MethodOptions.Select(option => option.Id));
        Assert.Equal("native installer (recommended)", wizard.MethodOptions[0].Text);
        Assert.True(wizard.MethodOptions[0].IsChecked);
        Assert.Contains("sh -c install.sh", wizard.InstallHelp);
        Assert.Contains("not installed on this computer", wizard.InstallIntro);

        wizard.MethodOptions[1].Choose.Execute("Npm");
        Assert.False(wizard.CanInstall);
        wizard.MethodOptions[0].Choose.Execute("Native");
        wizard.InstallCommand.Execute(null);

        Assert.Equal([(null, AgentKind.Codex, Domain.Installations.InstallMethod.Native)], _actions.Installs);
        Assert.Equal("Waiting for Codex to appear on this computer…", wizard.BusyText);

        wizard.Show(Facts(here: [AgentKind.Claude, AgentKind.Codex], hereSignedIn: [AgentKind.Claude]));

        Assert.Equal(AddSubscriptionStep.Subscription, wizard.Step);
        Assert.True(wizard.ShowSignIn);
    }

    [Fact]
    public void A_new_server_runs_add_machine_inside_with_the_agent_ticked_and_goes_on_to_the_subscription()
    {
        var wizard = Wizard(AgentKind.Codex, Facts());
        Choose(wizard, MachineOption.NewServer);
        wizard.NextCommand.Execute(null);

        var server = wizard.Server!;
        Assert.True(wizard.IsServerSteps);
        Assert.False(server.ShowStepHeader);
        Assert.Equal(AddSubscriptionStep.Server, wizard.Step);
        Assert.True(server.CanGoBack);
        server.BackCommand.Execute(null);
        Assert.Equal(AddSubscriptionStep.Machine, wizard.Step);

        wizard.NextCommand.Execute(null);
        Assert.Same(server, wizard.Server);
        _box = "pw";
        server.NextCommand.Execute(null);
        server.TrustCommand.Execute(null);
        Assert.Equal(AddSubscriptionStep.Access, wizard.Step);
        var codex = server.AgentChoices.Single(choice => choice.Agent == AgentKind.Codex);
        Assert.True(codex is { IsChecked: true, IsLocked: true });
        codex.Toggle.Execute(AgentKind.Codex);
        Assert.True(server.AgentChoices.Single(choice => choice.Agent == AgentKind.Codex).IsChecked);
        Assert.Equal("Codex stays ticked: the new subscription needs it.", server.RequiredAgentNote);

        var stored = Machine.Server("new-box", "new box", new SshEndpoint("203.0.113.20", 22, "agents-tray", null));
        _machines.Run = new TaskCompletionSource<MachineRunOutcome>();
        server.CheckCommand.Execute(null);
        server.SetUpCommand.Execute(null);
        Assert.True(wizard.IsRunning);
        _machines.Run.SetResult(new MachineRunOutcome { Machine = stored });

        Assert.Contains(AgentKind.Codex, _machines.SetUps.Single().Request.Agents);
        Assert.True(server.CanContinue);
        server.ContinueCommand.Execute(null);

        Assert.Equal(AddSubscriptionStep.Subscription, wizard.Step);
        Assert.Equal(SubscriptionForm.Waiting, wizard.Form);
        Assert.Equal("Waiting for new box to connect…", wizard.BusyText);
        Assert.True(wizard.Steps.Where(step => step.Step != AddSubscriptionStep.Subscription).All(step => step.IsDone));

        wizard.Show(Facts(extra: Connected(stored), extraScan: new ServerScan("new-box", Now)
            { Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = [AgentKind.Claude] }));
        Assert.True(wizard.ShowSignIn);
    }

    [Fact]
    public void Closing_the_window_ends_a_new_server_s_setup_session_and_empties_the_password_box()
    {
        var wizard = Wizard(AgentKind.Codex, Facts());
        Choose(wizard, MachineOption.NewServer);
        wizard.NextCommand.Execute(null);
        _box = "pw";
        wizard.Server!.NextCommand.Execute(null);
        wizard.Server.TrustCommand.Execute(null);
        wizard.Server.CheckCommand.Execute(null);

        wizard.Closed();

        Assert.Equal(["session-1"], _machines.Ended);
        Assert.Equal("", _box);
    }

    [Fact]
    public void Back_from_the_install_step_returns_to_the_machine_step_with_the_choice_kept()
    {
        var wizard = Wizard(AgentKind.Codex, Facts(here: [AgentKind.Claude]));
        Choose(wizard, MachineIds.Local);
        wizard.NextCommand.Execute(null);

        Assert.True(wizard.CanGoBack);
        wizard.BackCommand.Execute(null);

        Assert.Equal(AddSubscriptionStep.Machine, wizard.Step);
        Assert.True(wizard.MachineOptions[0].IsChecked);
    }

    [Fact]
    public void Nothing_can_go_on_before_the_scan_says_what_is_installed()
    {
        var wizard = Wizard(AgentKind.Codex, MachineFacts.None);

        Assert.Equal("This computer", wizard.MachineOptions[0].Text);
        Assert.Equal(En.ReadingMachine, wizard.MachineOptions[0].Detail);
        Assert.False(wizard.CanNext);
    }

    [Fact]
    public void The_texts_follow_the_language()
    {
        var wizard = Wizard(AgentKind.Antigravity, Facts());

        wizard.ShowTexts(Texts.For(Language.Ru));

        Assert.Equal("Добавить подписку Antigravity", wizard.Title);
        Assert.Equal("Машина", wizard.Steps[0].Name);
        Assert.Equal("Новый сервер…", wizard.MachineOptions[^1].Text);
    }

    private static void Choose(AddSubscriptionViewModel wizard, string value)
    {
        wizard.MachineOptions.Single(option => option.Value == value).Choose.Execute(value);
    }

    private static IReadOnlyList<AddSubscriptionStep> Path(AddSubscriptionViewModel wizard)
    {
        return wizard.Steps.Select(step => step.Step).ToList();
    }

    private static Machine Connected(Machine server)
    {
        return server with { Connection = new MachineConnection(MachineConnectionState.Connected, Now) };
    }

    /// <summary>
    ///     This computer ("host"), build box (connected, Claude and Codex installed) and lab (unreachable); the scan with
    ///     what is installed and signed in here and on build box.
    /// </summary>
    private static MachineFacts Facts(AgentKind[]? here = null, AgentKind[]? hereSignedIn = null,
        AgentKind[]? serverSignedIn = null, Machine? extra = null, ServerScan? extraScan = null)
    {
        var build = Connected(Machine.Server(Build, "build box", new SshEndpoint("203.0.113.10", 22, "admin", null)));
        var lab = Machine.Server(Lab, "lab", new SshEndpoint("198.51.100.7", 22, "admin", null)) with
        {
            Connection = new MachineConnection(MachineConnectionState.Unreachable, Now)
                { Problem = ServerProblem.Unreachable }
        };
        IReadOnlyList<Machine> machines = [Machine.Local("host"), build, lab, .. extra is null ? [] : new[] { extra }];
        var scan = new SessionsSnapshot([], null, new Dictionary<string, AccountUsage>(), null, [], [], false, Now)
        {
            Installed = here ?? [AgentKind.Claude, AgentKind.Codex],
            SignedIn = hereSignedIn ?? [AgentKind.Claude, AgentKind.Codex],
            Servers =
            [
                new ServerScan(Build, Now)
                {
                    Installed = [AgentKind.Claude, AgentKind.Codex],
                    SignedIn = serverSignedIn ?? [AgentKind.Claude, AgentKind.Codex]
                },
                .. extraScan is null ? [] : new[] { extraScan }
            ]
        };
        return new MachineFacts(machines, scan);
    }
}
