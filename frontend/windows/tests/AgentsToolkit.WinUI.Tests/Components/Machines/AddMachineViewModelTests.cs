using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

public class AddMachineViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private readonly FakeMachineActions _actions = new();
    private string _box = "";

    private AddMachineViewModel Form(params AgentKind[] here)
    {
        var form = new AddMachineViewModel(_actions, En, here) { Address = "203.0.113.10", Login = "admin" };
        form.AttachPassword(() => _box, () => _box = "");
        return form;
    }

    /// <summary>Server → host key → access, the key and the name as the form proposes them.</summary>
    private AddMachineViewModel AtAccess(string password = "pw")
    {
        var form = Form(AgentKind.Claude);
        _box = password;
        form.NextCommand.Execute(null);
        form.TrustCommand.Execute(null);
        return form;
    }

    [Fact]
    public void The_step_header_names_each_step_by_its_id_the_current_one_marked()
    {
        var form = AtAccess();

        Assert.Equal(["add-machine-step:Server", "add-machine-step:HostKey", "add-machine-step:Access",
            "add-machine-step:Check", "add-machine-step:Install"], form.Steps.Select(step => step.Id));
        Assert.Equal(AddMachineStep.Access, form.Steps.Single(step => step.IsCurrent).Step);
        Assert.Equal([AddMachineStep.Server, AddMachineStep.HostKey], form.Steps.Where(step => step.IsDone).Select(step => step.Step));
    }

    [Fact]
    public void The_server_step_checks_address_port_login_and_key_file_as_ssh_reads_them()
    {
        var form = Form();
        form.Address = "-oProxyCommand=x";
        form.NextCommand.Execute(null);
        Assert.Equal(En.AddressInvalid, form.Error);

        form.Address = "203.0.113.10";
        form.PortText = "70000";
        form.NextCommand.Execute(null);
        Assert.Equal(En.PortInvalid, form.Error);

        form.PortText = "22";
        form.Login = "";
        form.NextCommand.Execute(null);
        Assert.Equal(En.LoginInvalid, form.Error);

        form.Login = "admin";
        form.ChooseAuthCommand.Execute("KeyFile");
        form.NextCommand.Execute(null);
        Assert.Equal(En.KeyFileMissing, form.Error);
        Assert.Equal(AddMachineStep.Server, form.Step);
        Assert.Equal(En.SudoPasswordField, form.PasswordLabel);
    }

    [Fact]
    public void The_host_key_is_shown_then_trusted_and_a_moved_key_is_shown_again()
    {
        var form = Form();
        form.NextCommand.Execute(null);

        Assert.Equal(AddMachineStep.HostKey, form.Step);
        Assert.Equal("SHA256:abc", form.Fingerprint);
        Assert.True(form.HostKeyUntrusted);

        _actions.TrustAnswers = false;
        _actions.Offer = _actions.Offer with { Fingerprint = "SHA256:other" };
        form.TrustCommand.Execute(null);
        Assert.Equal(AddMachineStep.HostKey, form.Step);
        Assert.True(form.HostKeyMoved);
        Assert.Equal("SHA256:other", form.Fingerprint);

        _actions.TrustAnswers = true;
        form.TrustCommand.Execute(null);
        Assert.Equal(AddMachineStep.Access, form.Step);
    }

    [Fact]
    public void Back_from_access_shows_the_key_just_trusted_as_trusted_and_goes_on_without_asking_again()
    {
        var form = AtAccess();
        var trusts = 0;
        _actions.Trusted += () => trusts++;

        form.BackCommand.Execute(null);

        Assert.Equal(AddMachineStep.HostKey, form.Step);
        Assert.True(form.HostKeyTrusted);
        Assert.False(form.HostKeyMoved);
        form.TrustCommand.Execute(null);
        Assert.Equal(AddMachineStep.Access, form.Step);
        Assert.Equal(0, trusts);
    }

    [Fact]
    public void The_access_step_proposes_the_address_as_name_an_ed25519_key_and_the_agents_used_here()
    {
        var form = AtAccess();

        Assert.Equal("203.0.113.10", form.Name);
        Assert.Equal("/home/user/.ssh/id_ed25519.pub", form.SelectedKey);
        Assert.Equal([true, false, false], form.AgentChoices.Select(choice => choice.IsChecked));

        form.AgentChoices[1].Toggle.Execute("Codex");
        Assert.True(form.AgentChoices[1].IsChecked);
        form.NewKeyCommand.Execute(null);
        Assert.Equal("/home/user/.ssh/id_ed25519_agents_toolkit.pub", form.SelectedKey);
        Assert.Equal(3, form.KeyOptions.Count);
    }

    [Fact]
    public void The_password_is_read_for_the_probe_only_and_the_box_is_cleared_after_it()
    {
        var form = AtAccess("s3cret pass");

        form.CheckCommand.Execute(null);

        Assert.Equal("s3cret pass", _actions.Logins.Single().Password);
        Assert.Equal(SetupAuth.Password, _actions.Logins.Single().Auth);
        Assert.Equal("", _box);
        Assert.Equal(AddMachineStep.Check, form.Step);
        Assert.True(form.CanSetUp);
        Assert.Contains(form.Findings, finding => finding.Value.Contains("tmux", StringComparison.Ordinal));
        Assert.DoesNotContain(typeof(AddMachineViewModel).GetProperties(), property => property.Name.Contains("Password",
            StringComparison.Ordinal) && property.PropertyType == typeof(string) && property.Name != nameof(form.PasswordLabel));
    }

    [Fact]
    public void A_refused_login_goes_back_to_the_server_step_with_what_to_do()
    {
        _actions.Probe = new MachineProbe { Failure = new SetupFailure(SetupFailureReason.AuthenticationFailed, "Permission denied") };
        var form = AtAccess();

        form.CheckCommand.Execute(null);

        Assert.Equal(AddMachineStep.Server, form.Step);
        Assert.Equal(En.FailAuthenticationFailed, form.Error);
        Assert.Equal("Permission denied", form.ErrorDetail);
        Assert.True(form.PasswordAgain);
    }

    [Fact]
    public void A_server_that_cannot_be_set_up_stays_on_the_check_with_its_refusal()
    {
        _actions.Probe = new MachineProbe
        {
            Session = "s", Failure = new SetupFailure(SetupFailureReason.UnsupportedOs, "debian 11"), OsName = "Debian 11"
        };
        var form = AtAccess();

        form.CheckCommand.Execute(null);

        Assert.Equal(AddMachineStep.Check, form.Step);
        Assert.Equal(En.FailUnsupportedOs, form.RefusalText);
        Assert.False(form.CanSetUp);
    }

    [Fact]
    public void An_older_part_of_this_install_is_updated_in_place()
    {
        _actions.Probe = _actions.Probe with
        {
            Existing = new ExistingInstall(ExistingInstallKind.Older) { Build = "0.9.0+old" }
        };
        var form = AtAccess();

        form.CheckCommand.Execute(null);

        Assert.Equal(En.UpdateInPlace, form.SetUpText);
        Assert.True(form.CanSetUp);
        Assert.True(form.CanCleanFirst);
        Assert.Contains("0.9.0+old", form.ExistingText, StringComparison.Ordinal);
    }

    [Fact]
    public void Another_install_s_part_is_cleaned_first_through_the_session_then_set_up()
    {
        _actions.Probe = _actions.Probe with
        {
            Failure = new SetupFailure(SetupFailureReason.ForeignInstall, "owner"),
            Existing = new ExistingInstall(ExistingInstallKind.Foreign)
        };
        var form = AtAccess();
        form.CheckCommand.Execute(null);
        Assert.False(form.CanSetUp);

        form.CleanFirstCommand.Execute(null);
        Assert.True(form.Clean!.RemovesAccount);
        form.Clean.CleanCommand.Execute(null);

        Assert.Equal(("session-1", CleanData.Everything), (_actions.Cleans.Single().Session, _actions.Cleans.Single().Data));
        Assert.True(form.CanSetUp);
        Assert.Equal(En.SetUp, form.SetUpText);
    }

    [Fact]
    public void The_setup_sends_name_key_and_agents_reports_its_steps_and_ends_its_session()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var form = AtAccess();
        form.Name = "  build box ";
        form.CheckCommand.Execute(null);

        form.SetUpCommand.Execute(null);
        var (run, session, request) = _actions.SetUps.Single();
        _actions.Report(new MachineProgress(run, SetupStep.Prepare, StepState.Done));

        Assert.Equal(AddMachineStep.Install, form.Step);
        Assert.Equal("session-1", session);
        Assert.Equal(new SetupRequest("build box", "/home/user/.ssh/id_ed25519.pub", [AgentKind.Claude]) with
            { Agents = request.Agents }, request);
        Assert.Equal([AgentKind.Claude], request.Agents);
        Assert.True(form.Run.IsRunning);
        Assert.True(form.Run.Rows[0].IsDone);

        _actions.Run.SetResult(new MachineRunOutcome());
        Assert.True(form.Succeeded);
        Assert.Equal("build box is set up.", form.DoneText);
        form.Closed();
        Assert.Empty(_actions.Ended);
    }

    [Fact]
    public void The_agents_sudo_is_asked_for_only_when_ticked()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var form = AtAccess();
        Assert.False(form.AgentsSudo);

        form.ToggleAgentsSudoCommand.Execute(null);
        form.CheckCommand.Execute(null);
        form.SetUpCommand.Execute(null);

        Assert.True(form.AgentsSudo);
        Assert.True(_actions.SetUps.Single().Request.AgentsSudo);
    }

    [Fact]
    public void A_failed_setup_retries_from_the_server_step_with_the_password_typed_again()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var form = AtAccess();
        form.CheckCommand.Execute(null);
        form.SetUpCommand.Execute(null);

        _actions.Run.SetResult(MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.StepFailed, "apt") { Step = SetupStep.Packages }));
        Assert.True(form.CanRetry);
        form.RetryCommand.Execute(null);

        Assert.Equal(AddMachineStep.Server, form.Step);
        Assert.True(form.PasswordAgain);
        Assert.Equal(En.RetryNeedsPassword, form.Error);
    }

    [Fact]
    public void Closing_ends_an_unused_session_and_empties_the_box()
    {
        var form = AtAccess();
        form.CheckCommand.Execute(null);
        _box = "typed again";

        form.Closed();

        Assert.Equal(["session-1"], _actions.Ended);
        Assert.Equal("", _box);
    }

    [Fact]
    public void A_cancel_asks_the_backend_and_waits_for_the_run_s_answer()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var form = AtAccess();
        form.CheckCommand.Execute(null);
        form.SetUpCommand.Execute(null);

        form.CancelRunCommand.Execute(null);

        Assert.Single(_actions.Cancelled);
        Assert.True(form.Run.IsCancelling);
        _actions.Run.SetResult(MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.Cancelled, "")));
        Assert.Equal(En.FailCancelled, form.Run.FailureTitle);
    }
}
