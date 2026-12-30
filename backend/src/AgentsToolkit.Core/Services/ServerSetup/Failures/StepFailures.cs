using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Failures;

/// <summary>
///     Why a step's ssh call failed, from what it left: ssh's exit code and messages when the remote command never
///     reported, the wrapper's own exit codes, sudo's refusals by their measured texts (classic sudo and sudo-rs,
///     docs/remote-agents/measurements/s1b-s6.md, A2), and the scripts' <c>agents-toolkit-refused:</c> lines.
/// </summary>
public static class StepFailures
{
    private const int TailLines = 6;

    private static readonly string[] NotAllowedTexts =
        ["is not in the sudoers file", "I'm afraid I can't do that", "is not allowed to execute", "not allowed to run sudo"];

    private static readonly string[] WrongPasswordTexts =
    [
        "incorrect password attempt", "Authentication failed", "no password was provided",
        "Authentication required but not attempted", "Sorry, try again"
    ];

    private static readonly string[] PasswordNeededTexts =
        ["a password is required", "interactive authentication is required"];

    private static readonly string[] ExpiredTexts = ["Password change required", "Your password has expired"];

    /// <summary>The remote command never reported: ssh did not get through, or the session was lost on the way.</summary>
    public static SetupFailure Connection(SshRun run, SetupStep step)
    {
        if (Has(run.Errors, ExpiredTexts)) return Of(SetupFailureReason.PasswordExpired, step, run.Errors);

        var ssh = SshFailures.Classify(run.ExitCode, run.Errors);
        return Of(ReasonOf(ssh.Kind), step, Tail(run.Lines, run.Errors, ssh.Detail));
    }

    /// <summary>ssh's own failure as a setup's reason.</summary>
    public static SetupFailureReason ReasonOf(SshFailureKind kind)
    {
        return kind switch
        {
            SshFailureKind.SshMissing => SetupFailureReason.SshMissing,
            SshFailureKind.HostKeyUnknown => SetupFailureReason.HostKeyUnknown,
            SshFailureKind.HostKeyChanged => SetupFailureReason.HostKeyChanged,
            SshFailureKind.AuthenticationFailed => SetupFailureReason.AuthenticationFailed,
            SshFailureKind.Unreachable => SetupFailureReason.Unreachable,
            SshFailureKind.RemoteCommandMissing => SetupFailureReason.NotInstalled,
            _ => SetupFailureReason.Failed
        };
    }

    /// <summary>Whether ssh itself refused (host key, login): trying the same call again would only fail again.</summary>
    public static bool IsFinal(SetupFailure failure)
    {
        return failure.Reason is SetupFailureReason.SshMissing or SetupFailureReason.HostKeyUnknown
            or SetupFailureReason.HostKeyChanged or SetupFailureReason.AuthenticationFailed
            or SetupFailureReason.PasswordExpired;
    }

    /// <summary>Why the wrapper or sudo kept a root step's script from running; null when the script ran.</summary>
    public static SetupFailure? Elevation(SshRun run, StepOutput output, SetupStep step)
    {
        return run.ExitCode switch
        {
            0 => null,
            RootWrapper.NoSudo => Of(SetupFailureReason.SudoMissing, step, run.Errors),
            RootWrapper.SudoNeedsPassword => Of(SetupFailureReason.SudoPasswordNeeded, step, run.Errors),
            RootWrapper.Damaged => Of(SetupFailureReason.StepFailed, step, Tail(run.Lines, run.Errors, "")),
            RootWrapper.NoPasswordLine or RootWrapper.NoTempFolder => Of(SetupFailureReason.Failed, step,
                Tail(run.Lines, run.Errors, "")),
            _ when output.Started => null,
            _ => Of(SudoReason(run.Errors), step, run.Errors)
        };
    }

    /// <summary>sudo's refusal by its words: not allowed, a terminal required, a wrong or missing password.</summary>
    public static SetupFailureReason SudoReason(string errors)
    {
        if (Has(errors, NotAllowedTexts)) return SetupFailureReason.NotAllowed;
        if (errors.Contains("you must have a tty", StringComparison.OrdinalIgnoreCase)) return SetupFailureReason.RequireTty;
        if (Has(errors, WrongPasswordTexts)) return SetupFailureReason.WrongPassword;

        return Has(errors, PasswordNeededTexts) ? SetupFailureReason.SudoPasswordNeeded : SetupFailureReason.Failed;
    }

    /// <summary>The helper run by the service user through sudo did not start: its rule or its file is gone.</summary>
    public static SetupFailure? Helper(SshRun run, StepOutput output, SetupStep step)
    {
        return run.ExitCode == 0 || output.Started ? null : Of(SetupFailureReason.HelperRefused, step, run.Errors);
    }

    /// <summary>The script ran and ended with an error: a refusal it named, else its output's end.</summary>
    public static SetupFailure Script(SshRun run, StepOutput output, SetupStep step)
    {
        var reason = output.First(StepOutput.Refused) switch
        {
            "foreign" => SetupFailureReason.ForeignInstall,
            "user-taken" => SetupFailureReason.ServiceUserTaken,
            "broken" => SetupFailureReason.BrokenInstall,
            "damaged" => SetupFailureReason.ArchiveDamaged,
            _ => SetupFailureReason.StepFailed
        };
        return Of(reason, step, Tail(output.Text, run.Errors, $"exit {run.ExitCode}"));
    }

    /// <summary>The last lines of the output and of stderr: the detail a failure carries.</summary>
    public static string Tail(IReadOnlyList<string> lines, string errors, string fallback)
    {
        var said = lines.Where(line => line.Trim().Length > 0 && StepOutput.MarkOf(line) is null).TakeLast(TailLines)
            .Concat(errors.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .TakeLast(TailLines));
        var text = string.Join("\n", said).Trim();
        return text.Length > 0 ? text : fallback;
    }

    private static SetupFailure Of(SetupFailureReason reason, SetupStep step, string detail)
    {
        return new SetupFailure(reason, detail.Trim()) { Step = step };
    }

    private static bool Has(string text, IEnumerable<string> any)
    {
        return any.Any(item => text.Contains(item, StringComparison.OrdinalIgnoreCase));
    }
}
