using AgentsToolkit.WinUI.Components.Settings;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Platform.Panels;
using AgentsToolkit.WinUI.Resources;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The settings in a window of their own, centred on the tray's screen. Choices wait in the view model's draft until
///     OK or Apply; closing the window (its close button, Esc, Cancel) drops the draft.
/// </summary>
internal sealed partial class TrayController
{
    private SettingsView? _settingsView;
    private PanelWindow? _settingsWindow;

    /// <summary>Hooks the settings' requests; called once the card exists.</summary>
    private void WireSettings()
    {
        _viewModel.SettingsOpenChanged += (_, _) => OnSettingsOpenChanged();
    }

    /// <summary>The tray menu's "Settings…" and the gear: opens the window, or brings it forward when it is open.</summary>
    private void ShowSettings()
    {
        if (_viewModel.SettingsOpen && _settingsWindow is not null)
        {
            _settingsWindow.BringForward();
            HideCardForPanel();
            return;
        }

        _viewModel.OpenSettings();
    }

    /// <summary>The settings opened (or brought forward) on <paramref name="page" />.</summary>
    private void ShowSettingsPage(SettingsPageId page)
    {
        ShowSettings();
        _viewModel.Settings.ShowPage(page);
    }

    private void OnSettingsOpenChanged()
    {
        if (_viewModel.SettingsOpen)
            OpenSettingsWindow();
        else
            CloseSettingsWindow();
    }

    private void OpenSettingsWindow()
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.BringForward();
            HideCardForPanel();
            return;
        }

        var view = new SettingsView(_viewModel.Settings);
        var window = new PanelWindow(view, _state.Texts.Settings, _trayArea, _logger);
        OpenWindows.Register("settings", window);
        window.Style(Colors);
        view.RequestedTheme = _view?.RequestedTheme ?? ElementTheme.Default;
        // A recording keeps every key from other apps: it must not outlive the window's focus.
        window.Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated) _shell.CancelHotkeyRecording();
        };
        // Esc first stops a rename or an add (a select's list closes itself), then closes the settings.
        window.Dismissed += (_, _) =>
        {
            if (!_viewModel.Settings.CancelEditing()) _viewModel.CloseSettings();
        };
        window.Closed += (_, _) => OnSettingsWindowGone(window);
        _settingsWindow = window;
        _settingsView = view;
        if (_options.IsScreenshotRun)
        {
            window.ShowForCapture(SettingsView.WindowSize);
            return;
        }

        window.Show(SettingsView.WindowSize);
        Dispatcher.TryEnqueue(view.FocusQuery);
        HideCardForPanel();
    }

    /// <summary>The settings window closed (its close button): the draft is dropped with it.</summary>
    private void OnSettingsWindowGone(PanelWindow window)
    {
        if (!ReferenceEquals(_settingsWindow, window)) return;

        _settingsWindow = null;
        _settingsView = null;
        _viewModel.CloseSettings();
    }

    private void CloseSettingsWindow()
    {
        if (_settingsWindow is not { } window) return;

        _settingsWindow = null;
        _settingsView = null;
        window.Close();
    }

    /// <summary>A dialog goes over the settings while they are the active window, else over the card.</summary>
    private XamlRoot? SettingsDialogRoot()
    {
        return _settingsWindow is { IsActive: true } ? _settingsView?.XamlRoot : null;
    }

    /// <summary>A language change renames the settings window (its title is set when it opens).</summary>
    private void RenameSettingsWindow()
    {
        if (_settingsWindow is not null) _settingsWindow.Title = _state.Texts.Settings;
    }

    /// <summary>A theme change restyles the settings window and its controls.</summary>
    private void RestyleSettingsWindow()
    {
        _settingsWindow?.Style(Colors);
        _settingsView?.RequestedTheme = _view?.RequestedTheme ?? ElementTheme.Default;
    }
}
