using System.Globalization;
using System.Text.RegularExpressions;
using AgentsTray.Core.IO;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Launch;

/// <summary>What macOS (TCC, "Automation") answers about the app sending Apple events to a terminal app.</summary>
public enum AutomationPermission
{
    Granted,
    Denied,

    /// <summary>Nobody has been asked yet (or the grant belongs to an older signature).</summary>
    NotDetermined,

    /// <summary>The terminal does not run, so it cannot be asked about: macOS asks the first time the app uses it.</summary>
    NotRunning,

    /// <summary>The question stayed unanswered for the whole wait.</summary>
    NoAnswer,

    Failed
}

/// <summary>
///     A terminal app the macOS shell drives through Apple events (<see cref="MacTerminalCommands" />,
///     <see cref="MacSessionFocus" />).
/// </summary>
public sealed record AutomationTarget(string Name, string BundleId);

/// <summary>What one target answered; <paramref name="Status" /> is the OSStatus behind it, when there was one.</summary>
public sealed record AutomationOutcome(
    AutomationTarget Target,
    AutomationPermission Permission,
    int? Status,
    bool Asked,
    string? Error = null);

/// <summary>
///     <c>--request-automation</c>: right after an install, macOS asks once whether the app may control Terminal (and
///     iTerm2),
///     instead of in the middle of work. The state is read first without a prompt; only an undecided target is asked, and
///     only
///     while it runs (the question needs a running target, and starting Terminal would open a window). The asking goes
///     through
///     AEDeterminePermissionToAutomateTarget in the app's own process; where that cannot be called (or gives an unexpected
///     status), through an osascript child that sends one harmless event (<c>count windows</c>). See AGENTS.md (Decisions,
///     Traps).
/// </summary>
public static partial class AutomationConsent
{
    public const string Switch = "--request-automation";

    /// <summary>
    ///     With <see cref="Switch" />: <c>--answers &lt;file&gt;</c>, where the installer (deploy-macos.sh) reads the
    ///     answers.
    /// </summary>
    public const string AnswersSwitch = "--answers";

    /// <summary>OSStatus values of AEDeterminePermissionToAutomateTarget and of an Apple event sent by osascript.</summary>
    public const int NoErr = 0;

    public const int ProcNotFound = -600;
    public const int EventTimedOut = -1712;
    public const int EventNotPermitted = -1743;
    public const int WouldRequireUserConsent = -1744;

    private const string WhereToChange = "System Settings > Privacy & Security > Automation > Agents Tray";

    public static readonly AutomationTarget Terminal = new("Terminal", "com.apple.Terminal");
    public static readonly AutomationTarget ITerm = new("iTerm2", "com.googlecode.iterm2");

    /// <summary>Terminal always (new agents open there); iTerm2 only when installed where session focus looks for it.</summary>
    public static IReadOnlyList<AutomationTarget> Targets(Func<string, bool> directoryExists)
    {
        return directoryExists(MacSessionFocus.ITermBundle) ? [Terminal, ITerm] : [Terminal];
    }

    public static AutomationPermission FromStatus(int status)
    {
        return status switch
        {
            NoErr => AutomationPermission.Granted,
            EventNotPermitted => AutomationPermission.Denied,
            WouldRequireUserConsent => AutomationPermission.NotDetermined,
            ProcNotFound => AutomationPermission.NotRunning,
            EventTimedOut => AutomationPermission.NoAnswer,
            _ => AutomationPermission.Failed
        };
    }

    /// <summary>
    ///     Reads the state of <paramref name="target" /> without a prompt and asks only when it is undecided, waiting up to
    ///     <paramref name="askTimeout" /> for the answer. <paramref name="determine" /> is
    ///     AEDeterminePermissionToAutomateTarget
    ///     (its argument: ask the user if needed); when it cannot be loaded, or answers with an unexpected status, the
    ///     osascript
    ///     probe runs instead.
    /// </summary>
    public static AutomationOutcome Request(AutomationTarget target, Func<bool, int> determine, ICommandRunner runner,
        TimeSpan askTimeout)
    {
        int state;
        try
        {
            state = determine(false);
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return ThroughOsaScript(target, runner, askTimeout,
                "AEDeterminePermissionToAutomateTarget unavailable: " + error.Message);
        }

        var now = FromStatus(state);
        if (now == AutomationPermission.Failed)
            return ThroughOsaScript(
                target, runner, askTimeout,
                $"AEDeterminePermissionToAutomateTarget returned {state.ToString(CultureInfo.InvariantCulture)}");

        if (now != AutomationPermission.NotDetermined) return new AutomationOutcome(target, now, state, false);

        var asking = Task.Run(() => determine(true));
        try
        {
            if (!asking.Wait(askTimeout))
                return new AutomationOutcome(target, AutomationPermission.NoAnswer, null, true);
        }
        catch (AggregateException error)
        {
            return new AutomationOutcome(target, AutomationPermission.Failed, null, true,
                error.InnerException?.Message ?? error.Message);
        }

        return new AutomationOutcome(target, FromStatus(asking.Result), asking.Result, true);
    }

    private static AutomationOutcome ThroughOsaScript(AutomationTarget target, ICommandRunner runner,
        TimeSpan askTimeout, string why)
    {
        var probed = FromProbe(target, runner.Run(Probe(target, askTimeout)));
        return probed with { Error = Join(why, "asked through osascript", probed.Error) };
    }

    /// <summary>
    ///     osascript, started by the app (so macOS names the app in the question): when the target runs, one event that
    ///     changes
    ///     nothing (<c>count windows</c>); <c>running</c> is answered without starting the target.
    /// </summary>
    public static ProcessStartSpec Probe(AutomationTarget target, TimeSpan askTimeout)
    {
        var seconds = Math.Max(1, (int)askTimeout.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        string[] script =
        [
            "on run argv",
            "set targetId to item 1 of argv",
            "if application id targetId is not running then return \"not running\"",
            $"with timeout of {seconds} seconds",
            "tell application id targetId to count windows",
            "end timeout",
            "return \"granted\"",
            "end run"
        ];
        return new ProcessStartSpec(
            MacTerminalCommands.OsaScript, [.. script.SelectMany(line => new[] { "-e", line }), target.BundleId],
            ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>What the probe printed: "granted" / "not running", or the error number osascript puts in parentheses.</summary>
    public static AutomationOutcome FromProbe(AutomationTarget target, CommandResult result)
    {
        if (result.Succeeded)
            return result.Output.Trim() switch
            {
                "granted" => new AutomationOutcome(target, AutomationPermission.Granted, NoErr, true),
                "not running" => new AutomationOutcome(target, AutomationPermission.NotRunning, ProcNotFound, false),
                var other => new AutomationOutcome(target, AutomationPermission.Failed, null, true,
                    "unexpected output: " + other)
            };

        if (StatusIn(result.Error) is { } status)
        {
            var permission = FromStatus(status);
            return new AutomationOutcome(target, permission, status, true,
                permission == AutomationPermission.Failed ? result.Error.Trim() : null);
        }

        return new AutomationOutcome(target, AutomationPermission.Failed, null, true, result.Error.Trim());
    }

    /// <summary>
    ///     Why an osascript launch of Terminal (<see cref="MacTerminalCommands" />: a new agent, a sign-in, a switch) failed:
    ///     Denied (the question was declined or timed out in TCC, or the app was refused earlier), NoAnswer (the Apple event
    ///     timed out while the question was up), else Failed.
    /// </summary>
    public static AutomationPermission FromLaunchFailure(CommandResult result)
    {
        return StatusIn(result.Error) is { } status && FromStatus(status) is var permission
                                                    && permission is AutomationPermission.Denied
                                                        or AutomationPermission.NoAnswer
            ? permission
            : AutomationPermission.Failed;
    }

    /// <summary>
    ///     The file the installer (deploy-macos.sh) reads the answers from: the full path after <see cref="AnswersSwitch" />,
    ///     else none. The app's stdout cannot carry them (Mac Catalyst sends Console output to the system log).
    /// </summary>
    public static string? AnswersFile(IReadOnlyList<string> args)
    {
        for (var i = 0; i < args.Count - 1; i++)
            if (args[i] == AnswersSwitch)
                return Host.IsFullPath(HostOs.MacOS, args[i + 1]) ? args[i + 1] : null;

        return null;
    }

    /// <summary>The last error number osascript put in parentheses.</summary>
    private static int? StatusIn(string error)
    {
        return ErrorNumber().Matches(error) is { Count: > 0 } matches
               && int.TryParse(matches[^1].Groups[1].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                   out var status)
            ? status
            : null;
    }

    /// <summary>The app.log line: granted / denied / not determined / not running / no answer / failed.</summary>
    public static string LogLine(AutomationOutcome outcome)
    {
        var status = outcome.Status is { } code ? $", OSStatus {code.ToString(CultureInfo.InvariantCulture)}" : "";
        var asked = outcome.Asked ? ", asked" : "";
        var error = outcome.Error is { Length: > 0 } text ? $" ({text})" : "";
        return
            $"automation: {outcome.Target.Name} ({outcome.Target.BundleId}): {Word(outcome.Permission)}{asked}{status}{error}";
    }

    /// <summary>The line the installer shows for a target.</summary>
    public static string ReportLine(AutomationOutcome outcome)
    {
        var text = outcome.Permission switch
        {
            AutomationPermission.Granted => outcome.Asked ? "allowed" : "already allowed",
            AutomationPermission.Denied => $"not allowed; to allow it later: {WhereToChange}",
            AutomationPermission.NotRunning => "not running, so not asked; macOS asks the first time the app uses it",
            AutomationPermission.NoAnswer => "no answer in time; macOS asks again the first time the app uses it",
            AutomationPermission.NotDetermined => "not decided; macOS asks the first time the app uses it",
            _ => "could not ask (see app.log); macOS asks the first time the app uses it"
        };
        return $"{outcome.Target.Name}: {text}";
    }

    public static string Word(AutomationPermission permission)
    {
        return permission switch
        {
            AutomationPermission.Granted => "granted",
            AutomationPermission.Denied => "denied",
            AutomationPermission.NotDetermined => "not determined",
            AutomationPermission.NotRunning => "not running",
            AutomationPermission.NoAnswer => "no answer",
            _ => "failed"
        };
    }

    private static string Join(params string?[] parts)
    {
        return string.Join("; ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    // osascript: "execution error: Not authorized to send Apple events to Terminal. (-1743)"
    [GeneratedRegex(@"\((-?\d+)\)")]
    private static partial Regex ErrorNumber();
}