using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Core.Services.Sessions.Codex;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class RunPlannerTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    /// <summary>Agents that find nothing on their own: Windows places under an empty home, no PATH.</summary>
    private static (RunPlanner Planner, AppPaths Paths, ListLogger<RunPlannerTests> Log) Make(TempDir dir,
        ServerAgentNotes? server = null)
    {
        var agents = AgentsService.For(new AgentMachine(HostOs.Windows, new LocatorFolders(dir.Path, null, null), null),
            new ClaudePaths(dir.Combine(".claude")), new CodexPaths(dir.Combine(".codex")),
            AntigravityPaths.For(dir.Path));
        var paths = new AppPaths(dir.Combine("data"));
        var log = new ListLogger<RunPlannerTests>();
        return (new RunPlanner(agents, paths, new NoEnvironment(), log, server), paths, log);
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
    public void A_claude_subscription_runs_on_its_own_folder_and_one_not_set_up_is_refused()
    {
        using var dir = new TempDir();
        var (planner, paths, _) = Make(dir);
        var claude = dir.Write("claude.exe", "");
        var pref = new AgentVersionPref(claude, null);
        var work = new Account("work", "Work", false, Now);

        var spec = planner.Plan(Request(AgentKind.Claude, "work", dir.Path), new LaunchSettings(pref, work, null));
        var refused = Assert.Throws<RunRefusedException>(() =>
            planner.Plan(Request(AgentKind.Claude, "other", dir.Path), new LaunchSettings(pref, null, null)));

        Assert.Equal(claude, spec.FileName);
        Assert.Equal(paths.FolderFor(AgentKind.Claude, "work"), spec.Environment[ClaudeCommand.ConfigDirVariable]);
        Assert.True(Directory.Exists(paths.FolderFor(AgentKind.Claude, "work")));
        Assert.Null(spec.Environment[ClaudeCommand.TokenVariable]);
        Assert.Equal("1", spec.Environment["DISABLE_TELEMETRY"]);
        Assert.Equal("1", spec.Environment["DISABLE_ERROR_REPORTING"]);
        Assert.Contains("'other' is not set up", refused.Message);
    }

    [Fact]
    public void A_claude_subscription_with_a_browser_profile_starts_with_claude_in_chrome_on_but_not_its_sign_in()
    {
        using var dir = new TempDir();
        var (planner, _, _) = Make(dir);
        var claude = dir.Write("claude.exe", "");
        var codex = dir.Write("codex.exe", "");
        var work = new Account("work", "Work", false, Now);
        var browser = new BrowserProfile(BrowserKind.Chrome, "Profile 2");
        var settings = new LaunchSettings(new AgentVersionPref(claude, null), work, null) { Browser = browser };

        var withProfile = planner.Plan(Request(AgentKind.Claude, "work", dir.Path), settings);
        var without = planner.Plan(Request(AgentKind.Claude, "work", dir.Path), settings with { Browser = null });
        var signIn = planner.Plan(Request(AgentKind.Claude, "work", dir.Path) with { SignIn = true }, settings);
        var otherAgent = planner.Plan(Request(AgentKind.Codex, AccountsState.CodexMainId, dir.Path),
            new LaunchSettings(new AgentVersionPref(codex, null), null, null) { Browser = browser });

        Assert.Equal("1", withProfile.Environment[ClaudeCommand.ChromeVariable]);
        Assert.False(without.Environment.ContainsKey(ClaudeCommand.ChromeVariable));
        Assert.False(signIn.Environment.ContainsKey(ClaudeCommand.ChromeVariable));
        Assert.False(otherAgent.Environment.ContainsKey(ClaudeCommand.ChromeVariable));
    }

    [Fact]
    public void A_codex_subscription_runs_on_its_own_folder_made_when_missing()
    {
        using var dir = new TempDir();
        var (planner, paths, _) = Make(dir);
        var codex = dir.Write("codex.exe", "");
        var work = new Account("work", "Work", false, Now) { Agent = AgentKind.Codex };

        var spec = planner.Plan(Request(AgentKind.Codex, "work", dir.Path),
            new LaunchSettings(new AgentVersionPref(codex, null), work, null));

        var folder = paths.FolderFor(AgentKind.Codex, "work");
        Assert.Equal(folder, spec.Environment[CodexSessionScanner.HomeVariable]);
        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void On_a_server_codex_without_a_configuration_asks_in_its_sandbox_and_reads_the_notes()
    {
        using var dir = new TempDir();
        var notes = new ServerAgentNotes(dir.Path, false);
        var (planner, _, _) = Make(dir, notes);
        var codex = dir.Write("codex.exe", "");
        var plan = LaunchPresets.For(AgentKind.Codex).First(config => config.Id == "read-only");

        var plain = planner.Plan(Request(AgentKind.Codex, AccountsState.MainId, dir.Path),
            new LaunchSettings(new AgentVersionPref(codex, null), null, null));
        var chosen = planner.Plan(Request(AgentKind.Codex, AccountsState.MainId, dir.Path, "read-only"),
            new LaunchSettings(new AgentVersionPref(codex, null), null, [plan]));

        Assert.Equal(["-c", "analytics.enabled=false", "--sandbox", "workspace-write", "--ask-for-approval", "on-request"],
            plain.Arguments);
        Assert.Equal(["-c", "analytics.enabled=false", "--sandbox", "read-only", "--ask-for-approval", "on-request"],
            chosen.Arguments);
        Assert.Equal(notes.Block, File.ReadAllText(notes.FileFor(AgentKind.Codex, null)));
    }

    [Fact]
    public void A_sign_in_on_a_server_gets_no_configuration_and_writes_no_notes()
    {
        using var dir = new TempDir();
        var notes = new ServerAgentNotes(dir.Path, true);
        var (planner, _, _) = Make(dir, notes);
        var codex = dir.Write("codex.exe", "");

        var spec = planner.Plan(new RunRequest(AgentKind.Codex, AccountsState.MainId, null, dir.Path, true, null),
            new LaunchSettings(new AgentVersionPref(codex, null), null, null));

        Assert.Equal(["-c", "analytics.enabled=false", "login"], spec.Arguments);
        Assert.False(File.Exists(notes.FileFor(AgentKind.Codex, null)));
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