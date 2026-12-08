using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Apps;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Launch;

/// <summary>The launch methods' outcomes that open nothing: a method gone, an IDE without its helper.</summary>
public class LaunchMethodRoutingTests
{
    private sealed class NoCommands : ICommandRunner
    {
        public CommandResult Run(ProcessStartSpec spec, string? input = null)
        {
            return CommandResult.NotStarted("not in a test");
        }
    }

    private static (LaunchService Service, SettingsService Settings, AppPaths Paths) Make(TempDir dir)
    {
        var agents = AgentsService.For(new AgentMachine(HostOs.Windows, new LocatorFolders(dir.Path, null, null), null),
            new ClaudePaths(dir.Combine(".claude")), new CodexPaths(dir.Combine(".codex")),
            AntigravityPaths.For(dir.Path));
        var paths = new AppPaths(dir.Combine("data"));
        var state = new AppState(paths, AppConfig.Defaults(dir.Path), AccountsState.Initial(DateTimeOffset.UtcNow),
            new UnsavedSettingsStore());
        var settings = new SettingsService(state, NullLogger<SettingsService>.Instance);
        var machine = new Machine(dir.Path, dir.Combine("local"), dir.Combine("roaming"), dir.Combine("programs"));
        var apps = new LaunchApps(new LaunchAppScanner(HostOs.Windows, machine, () => "xterm"), new IdeRequests(paths),
            new IdeHelperInstaller(HostOs.Windows, paths, new NoCommands(), dir.Combine("none.jar"),
                NullLogger<IdeHelperInstaller>.Instance));
        var service = new LaunchService(agents, settings, new TrayCli(HostOs.Windows, dir.Write("agents-tray-cli.exe", "")),
            new ProcessLauncher(HostOs.Windows, NullLogger<ProcessLauncher>.Instance),
            NullLogger<LaunchService>.Instance, apps);
        return (service, settings, paths);
    }

    [Fact]
    public void A_method_that_is_not_on_the_machine_is_told_and_nothing_starts()
    {
        using var dir = new TempDir();
        var (service, settings, _) = Make(dir);
        settings.Apply(new Domain.Config.Draft.SettingsDraft(Methods: LaunchMethods.None.WithDefault("wezterm")));

        Assert.Equal(new LaunchOutcome.AppMissing("wezterm"),
            service.Launch(new LaunchRequest(dir.Path, AccountsState.MainId, null)));
    }

    [Fact]
    public void An_ide_without_the_helper_is_told_and_no_request_is_left()
    {
        using var dir = new TempDir();
        dir.Write("local/Programs/Microsoft VS Code/Code.exe", "");
        var (service, settings, paths) = Make(dir);
        settings.SetSubscriptionLaunch(Domain.Agents.AgentKind.Claude, AccountsState.MainId, LaunchAppIds.VsCode);

        var outcome = service.Launch(new LaunchRequest(dir.Path, AccountsState.MainId, null));

        Assert.Equal(new LaunchOutcome.HelperMissing(LaunchAppIds.VsCode, "Visual Studio Code"), outcome);
        Assert.False(Directory.Exists(paths.IdeRequestsDir));
        var vsCode = service.Apps(true).Find(LaunchAppIds.VsCode);
        Assert.Equal(LaunchHelperState.Missing, vsCode?.Helper);
    }

    [Fact]
    public void The_apps_list_starts_with_the_system_terminal_even_when_it_is_missing()
    {
        using var dir = new TempDir();
        var (service, _, _) = Make(dir);

        var apps = service.Apps(true);

        Assert.Equal(LaunchAppIds.WindowsTerminal, apps.SystemId);
        Assert.Equal(LaunchAppIds.WindowsTerminal, apps.Apps[0].Id);
    }

    [Fact]
    public void A_request_is_written_whole_for_the_helper_to_read()
    {
        using var dir = new TempDir();
        var requests = new IdeRequests(new AppPaths(dir.Path));
        var request = new IdeRequest("0123456789abcdef0123456789abcdef", LaunchAppIds.Cursor, "/home/user/Projects/site",
            "Claude", ["/opt/agents-tray/agents-tray-cli", "run", "--cwd", "/home/user/Projects/site", "--launch",
                "0123456789abcdef0123456789abcdef"],
            DateTimeOffset.FromUnixTimeSeconds(1_794_917_000));

        requests.Write(request);

        var text = File.ReadAllText(requests.FileOf(request.Id));
        Assert.Contains("\"version\": 1", text);
        Assert.Contains("\"app\": \"cursor\"", text);
        Assert.Contains("\"--launch\",", text);
        Assert.True(IdeRequest.IsId(request.Id));
        Assert.Contains("\"created\": \"2026-11-17T", text);
        Assert.True(requests.IsWaiting(request.Id));
        Assert.True(requests.Withdraw(request.Id));
        Assert.False(requests.IsWaiting(request.Id));
        Assert.False(requests.Withdraw(request.Id));
    }
}
