using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Focus;
using AgentsToolkit.Core.Services.Launch.Helpers;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class AutomationConsentTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    private static FakeRunner NoOsaScript()
    {
        return new FakeRunner((_, _) => throw new InvalidOperationException("osascript must not run"));
    }

    [Fact]
    public void Asks_about_iterm_only_when_it_is_installed()
    {
        Assert.Equal([AutomationConsent.Terminal], AutomationConsent.Targets(_ => false));
        Assert.Equal(
            [AutomationConsent.Terminal, AutomationConsent.ITerm],
            AutomationConsent.Targets(path => path == MacSessionFocus.ITermBundle));
        Assert.Equal("com.apple.Terminal", AutomationConsent.Terminal.BundleId);
        Assert.Equal("com.googlecode.iterm2", AutomationConsent.ITerm.BundleId);
    }

    [Theory]
    [InlineData(0, AutomationPermission.Granted)]
    [InlineData(-1743, AutomationPermission.Denied)]
    [InlineData(-1744, AutomationPermission.NotDetermined)]
    [InlineData(-600, AutomationPermission.NotRunning)]
    [InlineData(-1712, AutomationPermission.NoAnswer)]
    [InlineData(-50, AutomationPermission.Failed)]
    public void Maps_the_os_status(int status, AutomationPermission expected)
    {
        Assert.Equal(expected, AutomationConsent.FromStatus(status));
    }

    [Theory]
    [InlineData(0, AutomationPermission.Granted)]
    [InlineData(-1743, AutomationPermission.Denied)]
    [InlineData(-600, AutomationPermission.NotRunning)]
    public void A_decided_or_missing_target_is_not_asked(int state, AutomationPermission expected)
    {
        var calls = new List<bool>();

        var outcome = AutomationConsent.Request(AutomationConsent.Terminal, ask =>
        {
            calls.Add(ask);
            return state;
        }, NoOsaScript(), Wait);

        Assert.Equal(expected, outcome.Permission);
        Assert.False(outcome.Asked);
        Assert.Equal(state, outcome.Status);
        Assert.Equal([false], calls);
    }

    [Theory]
    [InlineData(0, AutomationPermission.Granted)]
    [InlineData(-1743, AutomationPermission.Denied)]
    public void An_undecided_target_is_asked_once(int answer, AutomationPermission expected)
    {
        var calls = new List<bool>();

        var outcome = AutomationConsent.Request(
            AutomationConsent.Terminal, ask =>
            {
                lock (calls)
                {
                    calls.Add(ask);
                }

                return ask ? answer : AutomationConsent.WouldRequireUserConsent;
            },
            NoOsaScript(), Wait);

        Assert.Equal(expected, outcome.Permission);
        Assert.True(outcome.Asked);
        Assert.Equal(answer, outcome.Status);
        Assert.Equal([false, true], calls);
    }

    [Fact]
    public void A_question_left_unanswered_ends_after_the_wait()
    {
        var answered = new TaskCompletionSource();

        var outcome = AutomationConsent.Request(
            AutomationConsent.Terminal,
            ask =>
            {
                if (ask) answered.Task.Wait(Wait);
                return ask ? 0 : AutomationConsent.WouldRequireUserConsent;
            },
            NoOsaScript(), TimeSpan.FromMilliseconds(50));
        answered.SetResult();

        Assert.Equal(AutomationPermission.NoAnswer, outcome.Permission);
        Assert.True(outcome.Asked);
        Assert.Null(outcome.Status);
    }

    [Fact]
    public void A_failing_question_is_reported()
    {
        var outcome = AutomationConsent.Request(
            AutomationConsent.Terminal,
            ask => ask ? throw new InvalidOperationException("boom") : AutomationConsent.WouldRequireUserConsent,
            NoOsaScript(), Wait);

        Assert.Equal(AutomationPermission.Failed, outcome.Permission);
        Assert.Equal("boom", outcome.Error);
    }

    [Fact]
    public void Without_the_function_osascript_asks()
    {
        var runner = new FakeRunner((_, _) => FakeRunner.Ok("granted\n"));

        var outcome = AutomationConsent.Request(AutomationConsent.Terminal,
            _ => throw new EntryPointNotFoundException("AEDeterminePermissionToAutomateTarget"), runner, Wait);

        Assert.Equal(AutomationPermission.Granted, outcome.Permission);
        Assert.Contains("osascript", outcome.Error, StringComparison.Ordinal);
        var spec = Assert.Single(runner.Calls).Spec;
        Assert.Equal(MacTerminalCommands.OsaScript, spec.FileName);
        Assert.Equal("com.apple.Terminal", spec.Arguments[^1]);
    }

    [Fact]
    public void An_unexpected_status_lets_osascript_ask()
    {
        var runner = new FakeRunner((_, _) =>
            FakeRunner.Fail(1, "execution error: Not authorized to send Apple events to Terminal. (-1743)"));

        var outcome = AutomationConsent.Request(AutomationConsent.Terminal, _ => -50, runner, Wait);

        Assert.Equal(AutomationPermission.Denied, outcome.Permission);
        Assert.Equal(-1743, outcome.Status);
        Assert.Contains("returned -50", outcome.Error, StringComparison.Ordinal);
        Assert.Single(runner.Calls);
    }

    [Fact]
    public void The_probe_sends_one_harmless_event_and_never_starts_the_target()
    {
        var spec = AutomationConsent.Probe(AutomationConsent.ITerm, TimeSpan.FromMinutes(2));
        var script = string.Join("\n", spec.Arguments.Where((_, index) => index % 2 == 1));

        Assert.Equal("com.googlecode.iterm2", spec.Arguments[^1]);
        Assert.All(spec.Arguments.SkipLast(1).Where((_, index) => index % 2 == 0), flag => Assert.Equal("-e", flag));
        Assert.Contains("if application id targetId is not running then return \"not running\"", script,
            StringComparison.Ordinal);
        Assert.Contains("with timeout of 120 seconds", script, StringComparison.Ordinal);
        Assert.Contains("tell application id targetId to count windows", script, StringComparison.Ordinal);
        Assert.DoesNotContain("activate", script, StringComparison.Ordinal);
        Assert.DoesNotContain("do script", script, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, "granted\n", "", AutomationPermission.Granted, 0)]
    [InlineData(0, "not running\n", "", AutomationPermission.NotRunning, -600)]
    [InlineData(1, "", "0:42: execution error: Not authorized to send Apple events to Terminal. (-1743)\n",
        AutomationPermission.Denied, -1743)]
    [InlineData(1, "", "0:42: execution error: Terminal got an error: AppleEvent timed out. (-1712)\n",
        AutomationPermission.NoAnswer, -1712)]
    [InlineData(1, "", "0:42: execution error: Application isn’t running. (-600)\n", AutomationPermission.NotRunning,
        -600)]
    [InlineData(1, "", "0:42: execution error: Something else (1). (-2700)\n", AutomationPermission.Failed, -2700)]
    public void Reads_what_the_probe_printed(int exitCode, string output, string error, AutomationPermission expected,
        int status)
    {
        var outcome =
            AutomationConsent.FromProbe(AutomationConsent.Terminal, new CommandResult(exitCode, output, error));

        Assert.Equal(expected, outcome.Permission);
        Assert.Equal(status, outcome.Status);
    }

    [Fact]
    public void A_probe_that_did_not_run_or_printed_nonsense_failed()
    {
        var notStarted = AutomationConsent.FromProbe(AutomationConsent.Terminal,
            CommandResult.NotStarted("/usr/bin/osascript did not finish in 130 s"));
        var odd = AutomationConsent.FromProbe(AutomationConsent.Terminal, new CommandResult(0, "3", ""));

        Assert.Equal(AutomationPermission.Failed, notStarted.Permission);
        Assert.Contains("did not finish", notStarted.Error, StringComparison.Ordinal);
        Assert.Equal(AutomationPermission.Failed, odd.Permission);
        Assert.Contains("unexpected output: 3", odd.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0:91: execution error: Not authorized to send Apple events to Terminal. (-1743)\n",
        AutomationPermission.Denied)]
    [InlineData("0:91: execution error: Terminal got an error: AppleEvent timed out. (-1712)\n",
        AutomationPermission.NoAnswer)]
    [InlineData("0:91: execution error: Application isn’t running. (-600)\n", AutomationPermission.Failed)]
    [InlineData("0:91: execution error: Something else (1). (-2700)\n", AutomationPermission.Failed)]
    [InlineData("osascript: no such file\n", AutomationPermission.Failed)]
    public void Tells_why_a_terminal_launch_failed(string error, AutomationPermission expected)
    {
        Assert.Equal(expected, AutomationConsent.FromLaunchFailure(new CommandResult(1, "", error)));
    }

    [Fact]
    public void Finds_the_answers_file_of_install_sh()
    {
        Assert.Equal("/var/folders/xy/T/tmp.abc/automation.txt",
            AutomationConsent.AnswersFile([
                "--request-automation", "--answers", "/var/folders/xy/T/tmp.abc/automation.txt"
            ]));
        Assert.Null(AutomationConsent.AnswersFile(["--request-automation"]));
        Assert.Null(AutomationConsent.AnswersFile(["--request-automation", "--answers"]));
        Assert.Null(AutomationConsent.AnswersFile(["--request-automation", "--answers", "automation.txt"]));
    }

    [Fact]
    public void Logs_the_answer_in_plain_words()
    {
        var granted = new AutomationOutcome(AutomationConsent.Terminal, AutomationPermission.Granted, 0, true);
        var undecided =
            new AutomationOutcome(AutomationConsent.ITerm, AutomationPermission.NotDetermined, -1744, false);
        var failed = new AutomationOutcome(AutomationConsent.Terminal, AutomationPermission.Failed, null, true, "boom");

        Assert.Equal("automation: Terminal (com.apple.Terminal): granted, asked, OSStatus 0",
            AutomationConsent.LogLine(granted));
        Assert.Equal("automation: iTerm2 (com.googlecode.iterm2): not determined, OSStatus -1744",
            AutomationConsent.LogLine(undecided));
        Assert.Equal("automation: Terminal (com.apple.Terminal): failed, asked (boom)",
            AutomationConsent.LogLine(failed));
    }

    [Fact]
    public void Tells_install_sh_what_happened()
    {
        string Line(AutomationPermission permission, bool asked = true)
        {
            return AutomationConsent.ReportLine(new AutomationOutcome(AutomationConsent.Terminal, permission, null,
                asked));
        }

        Assert.Equal("Terminal: allowed", Line(AutomationPermission.Granted));
        Assert.Equal("Terminal: already allowed", Line(AutomationPermission.Granted, false));
        Assert.Contains("Privacy & Security > Automation > Agents Toolkit", Line(AutomationPermission.Denied),
            StringComparison.Ordinal);
        Assert.StartsWith("Terminal: not running, so not asked", Line(AutomationPermission.NotRunning, false),
            StringComparison.Ordinal);
        Assert.StartsWith("Terminal: no answer in time", Line(AutomationPermission.NoAnswer), StringComparison.Ordinal);
        Assert.StartsWith("Terminal: could not ask", Line(AutomationPermission.Failed), StringComparison.Ordinal);
    }
}