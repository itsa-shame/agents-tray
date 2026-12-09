using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Components.Card.Helpers;
using AgentsTray.WinUI.Components.Settings.Models;
using Microsoft.Extensions.Logging;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     The launch methods: the apps the backend found (asked at start and whenever the card opens; the settings' Method
///     page asks for itself), which the tiles' icons and "Launch in" menus show, and what an IDE launch tells late.
/// </summary>
internal sealed partial class TrayController
{
    /// <summary>Hooks the launch methods' events; called once the card's view model exists.</summary>
    private void WireLaunchMethods()
    {
        _backend.Launch.HelperSilent += (_, silence) => _actions.TellHelperSilent(silence, _viewModel.LaunchApps);
        _actions.LaunchStarted += OnLaunchStarted;
        _backend.Launch.LaunchSettled += (_, settled) =>
            Dispatcher.TryEnqueue(() => _viewModel.LaunchSettled(settled.Launch, DateTimeOffset.UtcNow));
        _actions.OpenMethodSettings = () => ShowSettingsPage(SettingsPageId.Method);
        _viewModel.Settings.LaunchAppsChanged += (_, _) => ShowLaunchApps(_viewModel.Settings.LaunchApps);
    }

    /// <summary>"New agent" looks busy until the launch settles, or <see cref="PendingLaunches.MaxAge" /> at the latest.</summary>
    private async void OnLaunchStarted(string id)
    {
        _viewModel.LaunchStarted(id, DateTimeOffset.UtcNow);
        await Task.Delay(PendingLaunches.MaxAge + TimeSpan.FromSeconds(1));
        _viewModel.ExpireLaunches(DateTimeOffset.UtcNow);
    }

    /// <summary>Asks the backend for the apps (a scan of a few seconds' age will do); the settings and the card follow.</summary>
    private async Task RefreshLaunchAppsAsync()
    {
        try
        {
            _viewModel.Settings.ShowLaunchApps(await _actions.LaunchAppsAsync(false));
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "launch: the apps could not be read");
        }
    }

    private void ShowLaunchApps(LaunchAppsSnapshot? apps)
    {
        _viewModel.LaunchApps = apps;
        if (_last is not null) _viewModel.Apply(_last, _state);
    }
}
