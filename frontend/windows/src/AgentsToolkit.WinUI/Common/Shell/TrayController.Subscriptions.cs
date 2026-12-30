using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Subscriptions;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;
using AgentsToolkit.WinUI.Resources;
using AgentsToolkit.WinUI.Platform.Panels;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The Add subscription window (<c>add-subscription</c>; docs/remote-agents/ui.md), opened for an agent from the
///     card's "+" and the tray menu: one at a time (another agent's request replaces a window that runs no setup), fed
///     the machines and every scan, which the timer reads as often as for an open card while the window is open (it
///     waits for an install, a sign-in, a new server's connection).
/// </summary>
internal sealed partial class TrayController
{
    private AddSubscriptionViewModel? _addSubscription;
    private PanelWindow? _addSubscriptionWindow;

    private void OpenAddSubscriptionWindow(AgentKind agent)
    {
        OpenAddSubscriptionWindow(agent, null);
    }

    /// <param name="machine">
    ///     The machine offered first (Settings › Subscriptions: the page's machine; null: this computer, or the first
    ///     with the agent).
    /// </param>
    private void OpenAddSubscriptionWindow(AgentKind agent, string? machine)
    {
        if (_addSubscriptionWindow is not null && _addSubscription is { } open)
        {
            if (open.Agent == agent || open.IsRunning)
            {
                _addSubscriptionWindow.BringForward();
                return;
            }

            _addSubscriptionWindow.Close();
        }

        var viewModel = new AddSubscriptionViewModel(agent, _actions, _state.Texts,
            embedding => new AddMachineViewModel(_actions, _state.Texts, _last?.Installed ?? [], embedding));
        viewModel.Show(MachineFactsNow());
        if (machine is not null) viewModel.Prefer(machine);
        var window = OpenPanel("add-subscription", new AddSubscriptionView(viewModel), viewModel.Title,
            AddSubscriptionView.WindowSize);
        viewModel.CloseRequested += (_, _) => window.Close();
        // Esc and the close button: a new server's setup keeps the window (it goes on in the backend if it is closed).
        window.Dismissed += (_, _) =>
        {
            if (!viewModel.IsRunning) window.Close();
        };
        window.Closed += (_, _) =>
        {
            viewModel.Closed();
            if (!ReferenceEquals(_addSubscriptionWindow, window)) return;

            _addSubscriptionWindow = null;
            _addSubscription = null;
            if (!_cardVisible) SetRefreshInterval(ClosedRefresh);
        };
        _addSubscriptionWindow = window;
        _addSubscription = viewModel;
        HideCard();
        SetRefreshInterval(OpenRefresh);
    }

    /// <summary>The machines and the last scan, for the Add subscription window.</summary>
    private MachineFacts MachineFactsNow()
    {
        return new MachineFacts(_machines, _last);
    }

    /// <summary>A scan, the machines or the subscriptions changed: the open Add subscription window sees it.</summary>
    private void ShowFactsToAddSubscription()
    {
        _addSubscription?.Show(MachineFactsNow());
    }

    private void RetextAddSubscription()
    {
        if (_addSubscription is not { } viewModel) return;

        viewModel.ShowTexts(_state.Texts);
        if (_addSubscriptionWindow is not null) _addSubscriptionWindow.Title = viewModel.Title;
    }
}
