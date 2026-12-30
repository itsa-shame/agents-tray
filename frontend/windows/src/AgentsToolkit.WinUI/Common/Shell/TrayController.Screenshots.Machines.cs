using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Shell.Demo;
using AgentsToolkit.WinUI.Components.Folders;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Components.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Platform.Panels;
using AgentsToolkit.WinUI.Resources;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     <c>--screenshots</c>' remote agents (docs/remote-agents/ui.md): made-up servers laid over the demo backend
///     (<see cref="DemoMachines" />), then the card with a server's tiles and sessions, Settings › Machines with its
///     Folder sync and Mutagen pages, the Subscriptions page on a server, each step of the Add machine window (with a server part there already and a failed
///     step), the Clean window and a folder's review, into <c>remote-*.png</c>. Afterwards the card shows the demo again.
/// </summary>
internal sealed partial class TrayController
{
    /// <summary>The settings window tall enough for the whole Folder sync page with a folder's details.</summary>
    private static readonly Size TallSettings = new(820, 1320);

    /// <param name="full">Every screen (the dark run); else only the card, the page and the run (light) or the texts' (Russian).</param>
    private async Task CaptureRemoteAsync(string folder, string name, bool full)
    {
        var now = DateTimeOffset.UtcNow;
        var local = (await _backend.Machines.ListAsync()).First();
        var machines = DemoMachines.Machines(local, BackendBuild.Current, now);
        var state = new DemoState(_state, accounts => DemoMachines.Accounts(accounts, now));
        ShowDemoMachines(machines, DemoMachines.Folders(now), DemoMachines.Scan(_last!, now), state);

        SelectTileKey(SubscriptionKeys(DemoMachines.BuildId, "main"));
        await CaptureCardAsync(Path.Combine(folder, $"remote-card-{name}.png"));
        if (full)
        {
            SelectTileKey(SubscriptionKeys(DemoMachines.LabId, "main"));
            await CaptureCardAsync(Path.Combine(folder, $"remote-card-unreachable-{name}.png"));
        }

        SelectTileKey("main");
        await CaptureAddSubscriptionAsync(folder, name, full, machines, DemoMachines.Scan(_last!, now));
        await CaptureMachinesPageAsync(folder, name, full);
        await CaptureAddMachineAsync(folder, name, full);
        if (full || name == "ru")
        {
            await CaptureCleanAsync(folder, name);
            await CaptureReviewAsync(folder, name);
            await CaptureAccessAsync(folder, name);
        }

        ShowDemoMachines([local], [], _last!, _state);
    }

    private void ShowDemoMachines(IReadOnlyList<Machine> machines, IReadOnlyList<Domain.Folders.FolderState> folders,
        SessionsSnapshot scan, IBackendState state)
    {
        _viewModel.Machines = machines;
        _viewModel.Folders = folders;
        _viewModel.Settings.ShowMachines(machines);
        _viewModel.Apply(scan, state);
    }

    private static string SubscriptionKeys(string machineId, string id)
    {
        return Domain.Accounts.SubscriptionKeys.Of(machineId, id);
    }

    private void SelectTileKey(string key)
    {
        _viewModel.Accounts.FirstOrDefault(item => item.Row.Key == key)?.Commands.SelectAccount.Execute(key);
    }

    private async Task CaptureMachinesPageAsync(string folder, string name, bool full)
    {
        _viewModel.OpenSettings();
        _viewModel.Settings.ShowPage(SettingsPageId.Machines, DemoMachines.BuildId);
        _settingsWindow!.ShowForCapture(Components.Settings.SettingsView.WindowSize);
        await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"remote-machines-{name}.png"));
        _viewModel.Settings.ShowFolder(DemoMachines.BuildId, DemoMachines.Api);
        _settingsWindow.ShowForCapture(TallSettings);
        await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"remote-folders-{name}.png"));
        _settingsWindow.ShowForCapture(Components.Settings.SettingsView.WindowSize);
        _viewModel.Settings.ShowPage(SettingsPageId.Mutagen, null);
        // After the page's own read of the demo backend, which has no sessions.
        await _viewModel.Settings.Mutagen.ReadAsync();
        _viewModel.Settings.Mutagen.Show(DemoMachines.Mutagen(_state.Info.DataDir));
        await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"remote-mutagen-{name}.png"));
        if (full)
        {
            _viewModel.Settings.ShowPage(SettingsPageId.Machines, DemoMachines.LabId);
            await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"remote-machines-unreachable-{name}.png"));
            _viewModel.Settings.ShowPage(SettingsPageId.Subscriptions, DemoMachines.BuildId);
            await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"remote-subscriptions-{name}.png"));
            _viewModel.Settings.ShowPage(SettingsPageId.Subscriptions, MachineIds.Local);
        }

        _viewModel.CloseSettings();
    }

    /// <summary>Each step of Add machine, driven through its commands over made-up answers.</summary>
    private async Task CaptureAddMachineAsync(string folder, string name, bool full)
    {
        var texts = _state.Texts;
        string[] steps = full ? ["server", "hostkey", "access", "check", "install"]
            : name == "light" ? ["install"]
            : ["check"];
        var add = new AddMachineViewModel(new DemoMachineActions(BackendBuild.Current), texts,
            [AgentKind.Claude, AgentKind.Codex]) { Address = "203.0.113.10", Login = "admin" };
        var window = OpenPanel("add-machine", new AddMachineView(add), texts.AddMachineTitle, AddMachineView.WindowSize);
        await CaptureStepAsync(steps, "server", folder, name, window);
        add.NextCommand.Execute(null);
        await CaptureStepAsync(steps, "hostkey", folder, name, window);
        add.TrustCommand.Execute(null);
        add.Name = "build box";
        await CaptureStepAsync(steps, "access", folder, name, window);
        add.CheckCommand.Execute(null);
        await CaptureStepAsync(steps, "check", folder, name, window);
        add.SetUpCommand.Execute(null);
        add.Run.ToggleOutputCommand.Execute(null);
        await CaptureStepAsync(steps, "install", folder, name, window);
        window.Close();
        if (!full) return;

        await CaptureAddVariantAsync(new DemoMachineActions(BackendBuild.Current) { OlderThere = true }, false,
            Path.Combine(folder, $"remote-add-existing-{name}.png"));
        await CaptureAddVariantAsync(new DemoMachineActions(BackendBuild.Current) { FailSetUp = true }, true,
            Path.Combine(folder, $"remote-add-failed-{name}.png"));
    }

    private async Task CaptureStepAsync(IReadOnlyList<string> steps, string step, string folder, string name,
        PanelWindow window)
    {
        if (steps.Contains(step))
            await CapturePanelAsync(() => window.Content, Path.Combine(folder, $"remote-add-{step}-{name}.png"));
    }

    /// <summary>The check step with a server part there, or the install step after a failure.</summary>
    private async Task CaptureAddVariantAsync(DemoMachineActions actions, bool setUp, string path)
    {
        var add = new AddMachineViewModel(actions, _state.Texts, [AgentKind.Claude])
            { Address = "203.0.113.10", Login = "admin" };
        var window = OpenPanel("add-machine", new AddMachineView(add), _state.Texts.AddMachineTitle,
            AddMachineView.WindowSize);
        add.NextCommand.Execute(null);
        add.TrustCommand.Execute(null);
        add.Name = "build box";
        add.CheckCommand.Execute(null);
        if (setUp)
        {
            add.SetUpCommand.Execute(null);
            add.Run.ToggleOutputCommand.Execute(null);
        }

        await CapturePanelAsync(() => window.Content, path);
        window.Close();
    }

    private async Task CaptureCleanAsync(string folder, string name)
    {
        var clean = new CleanMachineViewModel(new DemoMachineActions(BackendBuild.Current), _state.Texts, "build box",
            DemoMachines.BuildId, null);
        clean.ToggleProjectsCommand.Execute(null);
        var window = OpenPanel("clean-machine", new CleanWindowView(clean, new Mvvm.RelayCommand(() => { })),
            Texts.Fill(_state.Texts.CleanTitle, "build box"), CleanWindowView.WindowSize);
        await CapturePanelAsync(() => window.Content, Path.Combine(folder, $"remote-clean-{name}.png"));
        clean.CleanCommand.Execute(null);
        await CapturePanelAsync(() => window.Content, Path.Combine(folder, $"remote-clean-done-{name}.png"));
        window.Close();
    }

    private async Task CaptureAccessAsync(string folder, string name)
    {
        var access = new ServerAccessViewModel(DemoMachines.Access(), "build box", _state.Texts);
        var window = OpenPanel("server-access", new ServerAccessView(access), access.Title, ServerAccessView.WindowSize);
        await CapturePanelAsync(() => window.Content, Path.Combine(folder, $"remote-access-{name}.png"));
        window.Close();
    }

    private async Task CaptureReviewAsync(string folder, string name)
    {
        var review = new FolderReviewViewModel(DemoMachines.Review(), "build box", true, _state.Texts)
        {
            OwnPatterns = ".env\n.env.local"
        };
        var window = OpenPanel("folder-review", new FolderReviewView(review), review.Title, FolderReviewView.WindowSize);
        await CapturePanelAsync(() => window.Content, Path.Combine(folder, $"remote-review-{name}.png"));
        window.Close();
    }
}
