using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Apps;
using AgentsToolkit.Core.Services.Launch.Helpers;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Launch;

/// <summary>
///     An agent on a server (docs/remote-agents/PLAN.md, Launching): the terminal here runs the local runner with the
///     server and the launch; the server's subscription has its launch method by its key; a server's sign-in or CLI command
///     opens in a launch method's terminal, never an IDE.
/// </summary>
[Trait("Paths", "Windows")] // Windows Terminal's command lines take full Windows paths
public sealed class ServerLaunchTests
{
    private const string Launch = "0123456789abcdef0123456789abcdef";
    private const string ServerFolder = "/home/agents-toolkit/projects/site-0a1b2c3d";

    [Fact]
    public void A_new_agent_on_a_server_runs_the_local_runner_with_the_server_the_launch_and_the_copy()
    {
        using var dir = new TempDir();
        var (service, _, started) = Make(dir);

        var outcome = service.LaunchOnServer(Request(dir), new ServerRun("build", Launch, ServerFolder));

        Assert.Equal(new LaunchOutcome.Started(Launch), outcome);
        var terminal = Assert.Single(started);
        Assert.Equal("wt.exe", terminal.FileName);
        Assert.Equal(
            ["run", "--account", "main", "--machine", "build", "--launch", Launch, "--new", "--server-cwd", ServerFolder],
            terminal.Arguments.SkipWhile(argument => argument != "run"));
    }

    [Fact]
    public void Attaching_again_names_no_copy_so_nothing_new_starts_there()
    {
        using var dir = new TempDir();
        var (service, _, started) = Make(dir);

        service.LaunchOnServer(Request(dir) with { Agent = AgentKind.Codex, AccountId = "codex" },
            new ServerRun("build", Launch, null));

        Assert.Equal(["run", "--agent", "codex", "--machine", "build", "--launch", Launch],
            Assert.Single(started).Arguments.SkipWhile(argument => argument != "run"));
    }

    [Fact]
    public void The_server_s_subscription_has_its_own_launch_method_by_its_key()
    {
        using var dir = new TempDir();
        var (service, settings, started) = Make(dir);
        settings.SetSubscriptionLaunch(AgentKind.Claude, "build/main", "wezterm");

        Assert.Equal(new LaunchOutcome.AppMissing("wezterm"),
            service.LaunchOnServer(Request(dir), new ServerRun("build", Launch, ServerFolder)));
        Assert.Equal(new LaunchOutcome.Started(),
            service.Launch(new LaunchRequest(dir.Path, AccountsState.MainId, null)));
        Assert.Single(started);
    }

    [Fact]
    public void A_folder_that_is_not_here_starts_nothing()
    {
        using var dir = new TempDir();
        var (service, _, started) = Make(dir);

        var outcome = service.LaunchOnServer(Request(dir) with { Folder = dir.Combine("gone") },
            new ServerRun("build", Launch, ServerFolder));

        Assert.IsType<LaunchOutcome.FolderMissing>(outcome);
        Assert.Empty(started);
    }

    [Fact]
    public void A_server_s_command_opens_in_the_system_terminal_when_the_method_is_an_ide_or_not_here()
    {
        using var dir = new TempDir();
        var (service, settings, started) = Make(dir);
        settings.Apply(new Domain.Config.Draft.SettingsDraft(Methods: LaunchMethods.None.WithDefault("wezterm")));
        settings.SetSubscriptionLaunch(AgentKind.Codex, "build/codex", LaunchAppIds.VsCode);
        var ssh = new ProcessStartSpec(@"C:\Windows\System32\OpenSSH\ssh.exe", ["-t", "agents-tray-build"],
            ProcessStartSpec.NoEnvironment, null);

        Assert.Equal(new LaunchOutcome.Started(), service.OpenCommand("install", AgentKind.Claude, ssh));
        Assert.Equal(new LaunchOutcome.Started(),
            service.OpenCommand("sign-in", AgentKind.Codex, ssh, "build/codex"));
        Assert.All(started, spec => Assert.Equal("wt.exe", spec.FileName));
        Assert.All(started, spec => Assert.Equal(["-t", "agents-tray-build"], spec.Arguments.TakeLast(2)));
    }

    private static LaunchRequest Request(TempDir dir)
    {
        return new LaunchRequest(dir.Path, AccountsState.MainId, null) { MachineId = "build" };
    }

    private static (LaunchService Service, SettingsService Settings, List<ProcessStartSpec> Started) Make(TempDir dir)
    {
        var agents = AgentsService.For(new AgentMachine(HostOs.Windows, new LocatorFolders(dir.Path, null, null), null),
            new ClaudePaths(dir.Combine(".claude")), new CodexPaths(dir.Combine(".codex")),
            AntigravityPaths.For(dir.Path));
        var paths = new AppPaths(dir.Combine("data"));
        var state = new AppState(paths, AppConfig.Defaults(dir.Path), AccountsState.Initial(DateTimeOffset.UtcNow),
            new UnsavedSettingsStore());
        var settings = new SettingsService(state, NullLogger<SettingsService>.Instance);
        var machine = new Machine(dir.Path, dir.Combine("local"), dir.Combine("roaming"), dir.Combine("programs"));
        var apps = new LaunchApps(new LaunchAppScanner(HostOs.Windows, machine, () => "xterm"), new IdeLaunchPasses(paths),
            new IdeHelperInstaller(HostOs.Windows, new NoCommands(), dir.Combine("no-plugins"),
                NullLogger<IdeHelperInstaller>.Instance));
        var started = new List<ProcessStartSpec>();
        var launcher = new ProcessLauncher(HostOs.Windows, NullLogger<ProcessLauncher>.Instance, spec =>
        {
            started.Add(spec);
            return null;
        });
        var service = new LaunchService(agents, settings, new TrayCli(HostOs.Windows, dir.Write("agents-toolkit-cli.exe", "")),
            launcher, NullLogger<LaunchService>.Instance, apps);
        return (service, settings, started);
    }

    private sealed class NoCommands : ICommandRunner
    {
        public CommandResult Run(ProcessStartSpec spec, string? input = null)
        {
            return CommandResult.NotStarted("not in a test");
        }
    }
}
