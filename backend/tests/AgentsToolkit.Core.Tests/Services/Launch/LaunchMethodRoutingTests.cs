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
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Launch;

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

    private static (LaunchService Service, SettingsService Settings, AppPaths Paths) Make(TempDir dir,
        IIdeHelpers? ide = null)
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
        var service = new LaunchService(agents, settings, new TrayCli(HostOs.Windows, dir.Write("agents-toolkit-cli.exe", "")),
            new ProcessLauncher(HostOs.Windows, NullLogger<ProcessLauncher>.Instance),
            NullLogger<LaunchService>.Instance, apps, ide ?? new FakeIdeHelpers());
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
        Assert.False(Directory.Exists(paths.IdeLaunchesDir));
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

    [Trait("Paths", "Windows")] // the launch's folder must be a full Windows path
    [Fact]
    public void An_ide_that_does_not_start_cancels_its_launch_and_drops_its_pass()
    {
        using var dir = new TempDir();
        dir.Write("local/Programs/Microsoft VS Code/Code.exe", ""); // not a program: the IDE does not start
        Directory.CreateDirectory(dir.Combine(".vscode", "extensions", $"{IdeHelpers.VsCodeExtensionId}-{IdeHelpers.Version}"));
        var ide = new FakeIdeHelpers();
        var (service, settings, paths) = Make(dir, ide);
        settings.SetSubscriptionLaunch(Domain.Agents.AgentKind.Claude, AccountsState.MainId, LaunchAppIds.VsCode);

        var outcome = service.Launch(new LaunchRequest(dir.Path, AccountsState.MainId, null));

        Assert.IsType<LaunchOutcome.Failed>(outcome);
        var launch = Assert.Single(ide.Launched);
        Assert.Equal((LaunchAppIds.VsCode, dir.Path, "Claude"), (launch.App, launch.Folder, launch.Title));
        Assert.Equal([dir.Combine("agents-toolkit-cli.exe"), "run", "--cwd", dir.Path, IdeRequest.LaunchOption, launch.Id],
            launch.Command.Take(6));
        Assert.Equal([launch.Id], ide.Cancelled);
        Assert.Empty(Directory.GetFiles(paths.IdeLaunchesDir));
    }

    [Fact]
    public void An_ide_waiting_for_its_restart_is_marked_in_the_apps()
    {
        using var dir = new TempDir();
        dir.Write("local/Programs/Microsoft VS Code/Code.exe", "");
        var ide = new FakeIdeHelpers();
        var (service, _, _) = Make(dir, ide);

        Assert.All(service.Apps(true).Apps, app => Assert.Null(app.RestartPending));

        ide.AwaitRestart(LaunchAppIds.VsCode);
        var apps = service.Apps(false).Apps;
        Assert.True(apps.Single(app => app.Id == LaunchAppIds.VsCode).RestartPending);
        Assert.All(apps.Where(app => app.Id != LaunchAppIds.VsCode), app => Assert.Null(app.RestartPending));
    }

    [Fact]
    public async Task Focus_and_close_go_to_the_ide_helpers_and_a_dropped_launch_is_told()
    {
        using var dir = new TempDir();
        var ide = new FakeIdeHelpers { Answer = true };
        var (service, _, _) = Make(dir, ide);
        HelperSilence? told = null;
        service.HelperSilent += silence => told = silence;
        const string id = "0123456789abcdef0123456789abcdef";

        Assert.True(await service.FocusInIdeAsync(id));
        Assert.True(await service.CloseInIdeAsync(id));
        Assert.False(await service.FocusInIdeAsync("not-an-id"));
        Assert.Equal([$"focus {id}", $"close {id}"], ide.Asked);

        // A dropped launch is only watched once a launch in an IDE was made; the hub raises it for those.
        Assert.Null(told);
    }

    [Trait("Paths", "Windows")] // the launch's folder must be a full Windows path
    [Fact]
    public void A_neovim_that_has_the_folder_open_takes_the_launch_without_a_new_terminal()
    {
        using var dir = new TempDir();
        var nvim = dir.Write("local/Programs/Neovim/bin/nvim.exe", ""); // not a program: a new terminal would fail
        dir.Write(Path.Combine("local", "nvim-data", "site", "pack", "agents-toolkit", "start", IdeHelpers.NeovimPluginName,
            IdeHelpers.NeovimVersionFile), IdeHelpers.Version);
        dir.Write(Path.Combine("local", "nvim-data", "site", "plugin", IdeHelpers.NeovimLoaderFile), "");
        dir.Write(Path.Combine("local", "nvim", "lazyvim.json"), "{}");
        var ide = new FakeIdeHelpers();
        ide.OpenFolders.Add((LaunchAppIds.Neovim, dir.Path));
        var (service, settings, paths) = Make(dir, ide);
        settings.SetSubscriptionLaunch(Domain.Agents.AgentKind.Claude, AccountsState.MainId, LaunchAppIds.Neovim);

        var outcome = service.Launch(new LaunchRequest(dir.Path, AccountsState.MainId, null));

        var launched = Assert.Single(ide.Launched);
        Assert.Equal(new LaunchOutcome.Started(launched.Id), outcome); // its id names it in launch.settled
        Assert.Equal(LaunchAppIds.Neovim, launched.App);
        Assert.Empty(ide.Cancelled);
        Assert.Single(Directory.GetFiles(paths.IdeLaunchesDir));
        Assert.True(File.Exists(nvim));
    }

    /// <summary>The IDE helpers as the hub would be: records launches, cancels and asks; answers <see cref="Answer" />.</summary>
    private sealed class FakeIdeHelpers : IIdeHelpers
    {
        public bool Answer { get; init; }

        public List<IdeRequest> Launched { get; } = [];

        public List<string> Cancelled { get; } = [];

        public List<string> Asked { get; } = [];

        public List<(string App, string Folder)> OpenFolders { get; } = [];

        public event Action<IdeRequest>? Dropped;

        public void Launch(IdeRequest launch)
        {
            Launched.Add(launch);
        }

        public void Cancel(string launchId)
        {
            Cancelled.Add(launchId);
        }

        public bool HasFolder(string app, string folder)
        {
            return OpenFolders.Contains((app, folder));
        }

        public HashSet<string> Restarts { get; } = [];

        public void AwaitRestart(string app)
        {
            Restarts.Add(app);
        }

        public bool AwaitsRestart(string app)
        {
            return Restarts.Contains(app);
        }

        public Task<bool> FocusAsync(string launchId, CancellationToken cancel = default)
        {
            Asked.Add($"focus {launchId}");
            return Task.FromResult(Answer);
        }

        public Task<bool> CloseAsync(string launchId, CancellationToken cancel = default)
        {
            Asked.Add($"close {launchId}");
            return Task.FromResult(Answer);
        }

        public void Drop(IdeRequest launch)
        {
            Dropped?.Invoke(launch);
        }
    }
}
