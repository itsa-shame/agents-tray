using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

/// <summary>Each refusal by the exact text measured (docs/remote-agents/measurements/s1b-s6.md, A2 and A7).</summary>
public sealed class StepFailuresTests
{
    [Theory]
    // Not in sudoers: classic sudo (Ubuntu 22.04 adds the incident line), sudo-rs.
    [InlineData("tester is not in the sudoers file.", SetupFailureReason.NotAllowed)]
    [InlineData("tester is not in the sudoers file.  This incident will be reported.", SetupFailureReason.NotAllowed)]
    [InlineData("\nsudo: I'm sorry tester. I'm afraid I can't do that", SetupFailureReason.NotAllowed)]
    // A wrong password, one line then EOF: classic, sudo-rs; and the three-attempts forms.
    [InlineData("Sorry, try again.\n\nsudo: no password was provided\nsudo: 1 incorrect password attempt",
        SetupFailureReason.WrongPassword)]
    [InlineData("\nsudo: Authentication failed, try again.\n\nsudo: Authentication required but not attempted",
        SetupFailureReason.WrongPassword)]
    [InlineData("Sorry, try again.\nSorry, try again.\nsudo: 3 incorrect password attempts", SetupFailureReason.WrongPassword)]
    [InlineData("\nsudo: maximum 3 incorrect authentication attempts\nsudo: Authentication failed, try again.",
        SetupFailureReason.WrongPassword)]
    // requiretty (classic only; sudo-rs ignores it and runs).
    [InlineData("sudo: sorry, you must have a tty to run sudo", SetupFailureReason.RequireTty)]
    // A password is needed and none was given: classic, sudo-rs.
    [InlineData("sudo: a password is required", SetupFailureReason.SudoPasswordNeeded)]
    [InlineData("sudo: interactive authentication is required", SetupFailureReason.SudoPasswordNeeded)]
    // The lecture before a password read is not a refusal of its own: the refusal after it counts.
    [InlineData("We trust you have received the usual lecture from the local System\nSorry, try again.\nsudo: no password was provided",
        SetupFailureReason.WrongPassword)]
    [InlineData("something else entirely", SetupFailureReason.Failed)]
    public void Sudo_s_refusal_is_read_from_its_words(string errors, SetupFailureReason reason)
    {
        Assert.Equal(reason, StepFailures.SudoReason(errors));
    }

    [Fact]
    public void A_root_step_sudo_refused_ran_nothing_and_says_why()
    {
        var run = new SshRun(1, true, ["agents-toolkit-elevation: sudo-password"], "tester is not in the sudoers file.", false, false);

        var failure = StepFailures.Elevation(run, StepOutput.Of(run.Lines), SetupStep.Prepare);

        Assert.Equal(SetupFailureReason.NotAllowed, failure?.Reason);
        Assert.Equal(SetupStep.Prepare, failure?.Step);
    }

    [Theory]
    [InlineData(RootWrapper.NoSudo, SetupFailureReason.SudoMissing)]
    [InlineData(RootWrapper.SudoNeedsPassword, SetupFailureReason.SudoPasswordNeeded)]
    [InlineData(RootWrapper.Damaged, SetupFailureReason.StepFailed)]
    [InlineData(RootWrapper.NoPasswordLine, SetupFailureReason.Failed)]
    public void The_wrapper_s_own_exit_codes_are_their_reasons(int code, SetupFailureReason reason)
    {
        var run = new SshRun(code, true, [], "agents-toolkit: no sudo", false, false);

        Assert.Equal(reason, StepFailures.Elevation(run, StepOutput.Of([]), SetupStep.Probe)?.Reason);
    }

    [Fact]
    public void A_script_that_ran_and_failed_is_no_elevation_failure()
    {
        var run = new SshRun(1, true, ["agents-toolkit-elevation: root", "agents-toolkit-step: start"], "", false, false);

        Assert.Null(StepFailures.Elevation(run, StepOutput.Of(run.Lines), SetupStep.Packages));
    }

    [Theory]
    [InlineData("foreign", SetupFailureReason.ForeignInstall)]
    [InlineData("user-taken", SetupFailureReason.ServiceUserTaken)]
    [InlineData("broken", SetupFailureReason.BrokenInstall)]
    [InlineData("damaged", SetupFailureReason.ArchiveDamaged)]
    [InlineData("no-visudo", SetupFailureReason.StepFailed)]
    public void A_script_s_refusal_names_its_reason(string refused, SetupFailureReason reason)
    {
        var run = new SshRun(70, true, ["agents-toolkit-step: start", "agents-toolkit-refused: " + refused], "", false, false);

        Assert.Equal(reason, StepFailures.Script(run, StepOutput.Of(run.Lines), SetupStep.Prepare).Reason);
    }

    [Fact]
    public void A_failed_script_s_detail_is_the_end_of_its_output_and_errors()
    {
        var run = new SshRun(100, true, ["agents-toolkit-step: start", "E: Unable to locate package tmux"],
            "apt-get failed", false, false);

        var failure = StepFailures.Script(run, StepOutput.Of(run.Lines), SetupStep.Packages);

        Assert.Equal(SetupFailureReason.StepFailed, failure.Reason);
        Assert.Equal("E: Unable to locate package tmux\napt-get failed", failure.Detail);
    }

    [Theory]
    [InlineData(255, "admin@203.0.113.10: Permission denied (publickey,password,keyboard-interactive).",
        SetupFailureReason.AuthenticationFailed)]
    [InlineData(255, "Host key verification failed.", SetupFailureReason.HostKeyUnknown)]
    [InlineData(255, "@@@ WARNING: REMOTE HOST IDENTIFICATION HAS CHANGED! @@@\nHost key verification failed.",
        SetupFailureReason.HostKeyChanged)]
    [InlineData(255, "ssh: connect to host 203.0.113.10 port 22: Connection refused", SetupFailureReason.Unreachable)]
    [InlineData(1, "WARNING: Your password has expired.\nPassword change required but no TTY available.",
        SetupFailureReason.PasswordExpired)]
    [InlineData(-1, "close - IO is still pending on closed socket. read:1, write:1, io:0x1", SetupFailureReason.Failed)]
    public void An_ssh_that_never_reported_is_classified_by_its_messages(int code, string errors, SetupFailureReason reason)
    {
        var failure = StepFailures.Connection(new SshRun(code, false, [], errors, false, false), SetupStep.Probe);

        Assert.Equal(reason, failure.Reason);
    }

    [Theory]
    [InlineData(SetupFailureReason.AuthenticationFailed, true)]
    [InlineData(SetupFailureReason.HostKeyUnknown, true)]
    [InlineData(SetupFailureReason.PasswordExpired, true)]
    [InlineData(SetupFailureReason.Unreachable, false)]
    [InlineData(SetupFailureReason.Failed, false)]
    public void Only_a_lost_session_is_tried_again(SetupFailureReason reason, bool final)
    {
        Assert.Equal(final, StepFailures.IsFinal(new SetupFailure(reason, "")));
    }

    [Fact]
    public void The_helper_refused_by_sudo_never_started()
    {
        var run = new SshRun(1, true, [], "sudo: a password is required", false, false);

        Assert.Equal(SetupFailureReason.HelperRefused, StepFailures.Helper(run, StepOutput.Of([]), SetupStep.Clean)?.Reason);
    }
}
