using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Folders;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Components.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Platform.Panels;
using AgentsToolkit.WinUI.Resources;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     Remote agents' windows and data (docs/remote-agents/ui.md): the machines from <c>machines.list</c> and
///     <c>machines.changed</c> (the card's tiles and sessions, the settings), the runs' progress, and the windows of their
///     own — Add machine (<c>add-machine</c>), Clean (<c>clean-machine</c>) and a folder's review (<c>folder-review</c>),
///     each a panel window centred on the tray's screen.
/// </summary>
internal sealed partial class TrayController
{
    private PanelWindow? _addMachineWindow;
    private AddMachineViewModel? _addMachine;
    private PanelWindow? _cleanWindow;
    private IReadOnlyList<Machine> _machines = [];
    private PanelWindow? _accessWindow;
    private PanelWindow? _reviewWindow;

    /// <summary>Hooks the machines' notifications and windows; called once the card's view model exists.</summary>
    private void WireMachines()
    {
        _backend.Machines.Changed += (_, change) => Dispatcher.TryEnqueue(() => ShowMachines(change.Machines));
        _backend.Machines.Progress += (_, progress) => Dispatcher.TryEnqueue(() => _actions.ReportProgress(progress));
        _actions.OpenAddMachineWindow = OpenAddMachineWindow;
        _actions.OpenCleanWindow = OpenCleanWindow;
        _actions.OpenAddSubscriptionWindow = (machine, agent) => OpenAddSubscriptionWindow(agent, machine);
        _actions.ReviewFolder = ReviewFolderAsync;
        _actions.AskAccess = AskAccessAsync;
        _actions.NameOfMachine = id => _machines.FirstOrDefault(machine => machine.Id == id)?.Name ?? id ?? "";
        _viewModel.FolderRequested += (_, folder) =>
        {
            ShowSettings();
            _viewModel.Settings.ShowFolder(folder.MachineId, folder.LocalFolder);
        };
        _viewModel.MachineRequested += (_, machineId) => ShowSettingsPage(SettingsPageId.Machines, machineId);
        _ = LoadMachinesAsync();
    }

    /// <summary>The machines at start; <c>machines.changed</c> keeps them current.</summary>
    private async Task LoadMachinesAsync()
    {
        try
        {
            var machines = await _backend.Machines.ListAsync();
            Dispatcher.TryEnqueue(() => ShowMachines(machines));
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "machines: the list could not be read");
        }
    }

    private void ShowMachines(IReadOnlyList<Machine> machines)
    {
        _machines = machines;
        _viewModel.Machines = machines;
        _viewModel.Settings.ShowMachines(machines);
        if (_last is not null) _viewModel.Apply(_last, _state);
        ShowFactsToAddSubscription();
    }

    /// <summary>The settings opened (or brought forward) on <paramref name="page" /> with a machine chosen there.</summary>
    private void ShowSettingsPage(SettingsPageId page, string? machineId)
    {
        ShowSettings();
        _viewModel.Settings.ShowPage(page, machineId);
    }

    private void OpenAddMachineWindow()
    {
        if (_addMachineWindow is not null)
        {
            _addMachineWindow.BringForward();
            return;
        }

        var viewModel = new AddMachineViewModel(_actions, _state.Texts, _last?.Installed ?? []);
        var window = OpenPanel("add-machine", new AddMachineView(viewModel), _state.Texts.AddMachineTitle,
            AddMachineView.WindowSize);
        viewModel.CloseRequested += (_, _) => window.Close();
        viewModel.MachineAdded += (_, machine) =>
        {
            // The settings show the new server; the window the person set it up in stays in front with its result.
            ShowSettingsPage(SettingsPageId.Machines, machine.Id);
            window.BringForward();
        };
        // Esc and the close button: the session ends and the password box empties with the window.
        window.Dismissed += (_, _) =>
        {
            if (!viewModel.Run.IsRunning) window.Close();
        };
        window.Closed += (_, _) =>
        {
            viewModel.Closed();
            _addMachineWindow = null;
            _addMachine = null;
        };
        _addMachineWindow = window;
        _addMachine = viewModel;
    }

    private void OpenCleanWindow(Machine machine)
    {
        _cleanWindow?.Close();
        var viewModel = new CleanMachineViewModel(_actions, _state.Texts, machine.Name, machine.Id, null);
        PanelWindow? window = null;
        var close = new RelayCommand(() => window?.Close());
        window = OpenPanel("clean-machine", new CleanWindowView(viewModel, close),
            Resources.Texts.Fill(_state.Texts.CleanTitle, machine.Name), CleanWindowView.WindowSize);
        window.Dismissed += (_, _) =>
        {
            if (!viewModel.Run.IsRunning) window.Close();
        };
        window.Closed += (_, _) =>
        {
            viewModel.Detach();
            if (ReferenceEquals(_cleanWindow, window)) _cleanWindow = null;
        };
        _cleanWindow = window;
    }

    /// <summary>A folder's review in its window: the answers, or null when it was cancelled or closed.</summary>
    private Task<FolderAnswers?> ReviewFolderAsync(FolderReview review, bool forLaunch)
    {
        _reviewWindow?.Close();
        var name = _machines.FirstOrDefault(machine => machine.Id == review.MachineId)?.Name ?? review.MachineId;
        var viewModel = new FolderReviewViewModel(review, name, forLaunch, _state.Texts);
        var answer = new TaskCompletionSource<FolderAnswers?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var window = OpenPanel("folder-review", new FolderReviewView(viewModel), viewModel.Title,
            FolderReviewView.WindowSize);
        viewModel.Confirmed += (_, answers) =>
        {
            answer.TrySetResult(answers);
            window.Close();
        };
        viewModel.Cancelled += (_, _) => window.Close();
        window.Dismissed += (_, _) => window.Close();
        window.Closed += (_, _) =>
        {
            answer.TrySetResult(null);
            if (ReferenceEquals(_reviewWindow, window)) _reviewWindow = null;
        };
        _reviewWindow = window;
        return answer.Task;
    }

    /// <summary>What a server may have, asked in its window: the answer, or null when it was cancelled or closed.</summary>
    private Task<ServerAccessAnswer?> AskAccessAsync(ServerAccessOffer offer)
    {
        _accessWindow?.Close();
        var name = _machines.FirstOrDefault(machine => machine.Id == offer.MachineId)?.Name ?? offer.MachineId;
        var viewModel = new ServerAccessViewModel(offer, name, _state.Texts);
        var answer = new TaskCompletionSource<ServerAccessAnswer?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var window = OpenPanel("server-access", new ServerAccessView(viewModel), viewModel.Title,
            ServerAccessView.WindowSize);
        viewModel.Confirmed += (_, given) =>
        {
            answer.TrySetResult(given);
            window.Close();
        };
        viewModel.Cancelled += (_, _) => window.Close();
        window.Dismissed += (_, _) => window.Close();
        window.Closed += (_, _) =>
        {
            answer.TrySetResult(null);
            if (ReferenceEquals(_accessWindow, window)) _accessWindow = null;
        };
        _accessWindow = window;
        return answer.Task;
    }

    /// <summary>A panel window with <paramref name="content" />, registered by name, styled and shown.</summary>
    private PanelWindow OpenPanel(string name, FrameworkElement content, string title, Windows.Foundation.Size size)
    {
        var window = new PanelWindow(content, title, _trayArea, _logger);
        OpenWindows.Register(name, window);
        window.Style(Colors);
        content.RequestedTheme = _view?.RequestedTheme ?? ElementTheme.Default;
        if (_options.IsScreenshotRun)
            window.ShowForCapture(size);
        else
            window.Show(size);
        return window;
    }

    /// <summary>A language change renames the open machine windows' contents.</summary>
    private void RetextMachineWindows()
    {
        _addMachine?.ShowTexts(_state.Texts);
        if (_addMachineWindow is not null) _addMachineWindow.Title = _state.Texts.AddMachineTitle;
    }
}
