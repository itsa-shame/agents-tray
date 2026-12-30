using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class CachedVersionProbeTests
{
    [Fact]
    public void Asks_once_per_file_with_the_updaters_off_and_remembers_across_instances()
    {
        using var dir = new TempDir();
        var exe = dir.Write("agy.exe", "binary");
        var runner = new FakeRunner((_, _) => FakeRunner.Ok("1.5.18\n"));
        var cache = dir.Combine("probes.json");

        var first = new CachedVersionProbe(runner, cache).Version(AgentKind.Antigravity, exe);
        var again = new CachedVersionProbe(runner, cache).Version(AgentKind.Antigravity, exe);

        Assert.Equal(("1.5.18", "1.5.18"), (first, again));
        var call = Assert.Single(runner.Calls);
        Assert.Equal(["--version"], call.Spec.Arguments);
        Assert.Equal("true", call.Spec.Environment[UpdateFreeze.AgyVariable]);
        Assert.Equal("1", call.Spec.Environment[ClaudeUpdateSettings.Variable]);
    }

    [Fact]
    public void A_replaced_file_is_asked_again()
    {
        using var dir = new TempDir();
        var exe = dir.Write("codex.exe", "old");
        var answers = new Queue<string>(["codex-cli 0.171.0", "codex-cli 0.172.0"]);
        var probe = new CachedVersionProbe(new FakeRunner((_, _) => FakeRunner.Ok(answers.Dequeue())),
            dir.Combine("probes.json"));

        var before = probe.Version(AgentKind.Codex, exe);
        File.WriteAllText(exe, "newer binary");
        var after = probe.Version(AgentKind.Codex, exe);

        Assert.Equal(("0.171.0", "0.172.0"), (before, after));
    }

    [Fact]
    public void A_failed_call_is_remembered_as_unknown_and_a_missing_file_is_not_run()
    {
        using var dir = new TempDir();
        var exe = dir.Write("claude.exe", "x");
        var runner = new FakeRunner((_, _) => FakeRunner.Fail());
        var probe = new CachedVersionProbe(runner, dir.Combine("probes.json"));

        Assert.Null(probe.Version(AgentKind.Claude, exe));
        Assert.Null(probe.Version(AgentKind.Claude, exe));
        Assert.Null(probe.Version(AgentKind.Claude, dir.Combine("missing.exe")));
        Assert.Single(runner.Calls);
    }
}