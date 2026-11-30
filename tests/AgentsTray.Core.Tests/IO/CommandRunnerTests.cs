using System.Diagnostics;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Presentation;

namespace AgentsTray.Core.Tests.IO;

public class CommandRunnerTests
{
    private static ProcessStartSpec Echo =>
        OperatingSystem.IsWindows() ? ProcessStartSpec.Of("findstr", ".") : ProcessStartSpec.Of("cat");

    private static ProcessStartSpec Slow => OperatingSystem.IsWindows()
        ? ProcessStartSpec.Of("ping", "-n", "6", "127.0.0.1")
        : ProcessStartSpec.Of("sleep", "5");

    [Fact]
    public void Runs_a_command_and_reads_its_output()
    {
        var result = new ProcessCommandRunner().Run(ProcessStartSpec.Of("dotnet", "--version"));

        Assert.True(result.Succeeded);
        Assert.Matches(@"\d+\.\d+", result.Output);
    }

    [Fact]
    public void Passes_input_through_stdin()
    {
        var result = new ProcessCommandRunner().Run(Echo, "through stdin\n");

        Assert.True(result.Succeeded);
        Assert.Contains("through stdin", result.Output);
    }

    [Fact]
    public void A_missing_program_or_a_slow_one_is_reported_not_thrown()
    {
        var missing = new ProcessCommandRunner().Run(ProcessStartSpec.Of("agents-tray-no-such-program"));
        var slow = new ProcessCommandRunner(TimeSpan.FromMilliseconds(300)).Run(Slow);

        Assert.False(missing.Succeeded);
        Assert.Equal(-1, missing.ExitCode);
        Assert.NotEmpty(missing.Error);
        Assert.False(slow.Succeeded);
        Assert.Contains("did not finish", slow.Error);
    }

    [Fact]
    public void Environment_values_are_set_and_null_removes()
    {
        var info = new ProcessStartInfo("x");
        info.Environment["KEEP"] = "1";
        info.Environment["DROP"] = "1";
        info.Environment["GONE"] = "1";

        ProcessEnvironment.Apply(info, new Dictionary<string, string?> { ["DROP"] = null, ["NEW"] = "2" });
        ProcessEnvironment.Remove(info, ["GONE"]);

        Assert.Equal("1", info.Environment["KEEP"]);
        Assert.Equal("2", info.Environment["NEW"]);
        Assert.False(info.Environment.ContainsKey("DROP"));
        Assert.False(info.Environment.ContainsKey("GONE"));
    }

    [Fact]
    public void Limit_and_account_rows_answer_what_the_card_shows()
    {
        var caution = new LimitRow("5-hour", 82, "82%", "", LimitLevel.Caution);
        var critical = caution with { Level = LimitLevel.Critical };
        var account = new AccountRow("main", "Main", "", true, false, new ValueList<LimitRow>([caution]), null, "");

        Assert.True(caution.IsCaution);
        Assert.False(caution.IsCritical);
        Assert.True(critical.IsCritical);
        Assert.Same(caution, account.FiveHour);
        Assert.Null(account.Weekly);
        Assert.False(account.HasNoData);
        Assert.False(account.HasUpdated);
        Assert.False(account.HasPlan);
    }
}