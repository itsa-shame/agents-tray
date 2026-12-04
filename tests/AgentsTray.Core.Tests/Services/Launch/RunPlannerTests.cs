using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Run;
using AgentsTray.Core.Services.Sessions.Codex;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Tests.Services.Launch;

public class RunPlannerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    /// <summary>Agents that find nothing on their own: Windows places under an empty home, no PATH.</summary>
    private static (RunPlanner Planner, AppPaths Paths, ListLogger<RunPlannerTests> Log) Make(TempDir dir)
    {
        var agents = AgentsService.For(new AgentMachine(HostOs.Windows, new LocatorFolders(dir.Path, null, null), null),
            new ClaudePaths(dir.Combine(".claude")), new CodexPaths(dir.Combine(".codex")),
            AntigravityPaths.For(dir.Path));
        var paths = new AppPaths(dir.Combine("data"));
        var log = new ListLogger<RunPlannerTests>();
        return (new RunPlanner(agents, paths, () => new ReversingProtector(), new NoEnvironment(), log), paths, log);
    }

    private static RunRequest Request(AgentKind agent, string account, string folder, string? config = null)
    {
        return new RunRequest(agent, account, null, folder, false, config);
    }

    [Fact]
    public void An_agent_found_nowhere_is_refused_with_its_command()
    {
        using var dir = new TempDir();
        var (planner, _, _) = Make(dir);

        var refused = Assert.Throws<RunRefusedException>(() => planner.Plan(
            Request(AgentKind.Codex, AccountsState.CodexMainId, dir.Path), new LaunchSettings(new(null, null), null, null)));

        Assert.Contains("Codex (codex) was not found", refused.Message);
    }

    [Fact]
    public void A_claude_subscription_runs_with_its_token_and_one_not_set_up_is_refused()
    {
        using var dir = new TempDir();
        var (planner, _, _) = Make(dir);
        var claude = dir.Write("claude.exe", "");
        var pref = new AgentVersionPref(claude, null);
        var work = new Account("work", "Work", false, "nekot", Now);

        var spec = planner.Plan(Request(AgentKind.Claude, "work", dir.Path), new LaunchSettings(pref, work, null));
        var refused = Assert.Throws<RunRefusedException>(() =>
            planner.Plan(Request(AgentKind.Claude, "other", dir.Path), new LaunchSettings(pref, null, null)));

        Assert.Equal(claude, spec.FileName);
        Assert.Equal("token", spec.Environment[ClaudeCommand.TokenVariable]);
        Assert.Contains("'other' is not set up", refused.Message);
    }

    [Fact]
    public void A_codex_subscription_runs_on_its_own_folder_made_when_missing()
    {
        using var dir = new TempDir();
        var (planner, paths, _) = Make(dir);
        var codex = dir.Write("codex.exe", "");
        var work = new Account("work", "Work", false, null, Now) { Agent = AgentKind.Codex };

        var spec = planner.Plan(Request(AgentKind.Codex, "work", dir.Path),
            new LaunchSettings(new AgentVersionPref(codex, null), work, null));

        var folder = paths.FolderFor(AgentKind.Codex, "work");
        Assert.Equal(folder, spec.Environment[CodexSessionScanner.HomeVariable]);
        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void A_configuration_that_is_gone_is_reported_and_left_out()
    {
        using var dir = new TempDir();
        var (planner, _, log) = Make(dir);
        var claude = dir.Write("claude.exe", "");

        var spec = planner.Plan(Request(AgentKind.Claude, AccountsState.MainId, dir.Path, "plan"),
            new LaunchSettings(new AgentVersionPref(claude, null), null, []));

        Assert.Equal(claude, spec.FileName);
        Assert.Contains(log.Lines, line => line.Level == LogLevel.Warning && line.Text.Contains("'plan' no longer exists"));
    }

    private sealed class ReversingProtector : ITokenProtector
    {
        public string Protect(string token)
        {
            return new string(token.Reverse().ToArray());
        }

        public string Unprotect(string protectedToken)
        {
            return new string(protectedToken.Reverse().ToArray());
        }
    }

    private sealed class NoEnvironment : IUserEnvironment
    {
        public string Where => "test";

        public string? Get(string name)
        {
            return null;
        }

        public void Set(string name, string? value)
        {
            throw new NotSupportedException();
        }
    }
}