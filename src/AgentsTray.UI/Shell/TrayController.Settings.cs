using AgentsTray.Core.Config;
using AgentsTray.UI.Card;

namespace AgentsTray.UI.Shell;

/// <summary>
/// The settings: in a window of its own, centred on the screen (where the platform has one, see
/// <c>IPlatformShell.SettingsInWindow</c>), else in place of the card's content. Also the global shortcuts:
/// registered whenever they change, and what each one does.
/// </summary>
public sealed partial class TrayController
{
    private Window? _settingsWindow;
    private SettingsPage? _settingsPage;
    private bool _settingsActive;
    private Hotkeys? _registeredHotkeys;

    /// <summary>The tray menu's "Settings…" and the gear: the card first where the settings open inside it.</summary>
    private void ShowSettings()
    {
        if (_viewModel.SettingsInCard)
        {
            ShowCard();
        }

        if (_viewModel.SettingsOpen && _settingsWindow is not null)
        {
            _shell.ShowPanelWindow(_settingsWindow, SettingsPage.WindowSize);
            HideCardForPanel();
            return;
        }

        _viewModel.OpenSettings();
    }

    private void OnSettingsOpenChanged()
    {
        if (_viewModel.SettingsInCard)
        {
            ResizeLater();
        }
        else if (_viewModel.SettingsOpen)
        {
            OpenSettingsWindow();
        }
        else
        {
            CloseSettingsWindow();
        }
    }

    private void OpenSettingsWindow()
    {
        if (_settingsWindow is not null)
        {
            _shell.ShowPanelWindow(_settingsWindow, SettingsPage.WindowSize);
            HideCardForPanel();
            return;
        }

        var page = new SettingsPage(_viewModel.Settings);
        var window = new Window(page) { Title = _state.Texts.Settings, TitleBar = PanelTitleBars.For(_shell.Os, _state.Texts.Settings, _colors) };
        window.Created += (_, _) =>
        {
            _shell.StylePanelWindow(window, _colors);
            if (_options.IsScreenshotRun)
            {
                _shell.ShowPanelWindowForCapture(window, SettingsPage.WindowSize);
                return;
            }

            _shell.ShowPanelWindow(window, SettingsPage.WindowSize);
            window.Dispatcher.Dispatch(page.FocusQuery);
        };
        window.Activated += (_, _) => _settingsActive = true;
        // A recording keeps every key from other apps: it must not outlive the window's focus.
        window.Deactivated += (_, _) =>
        {
            _settingsActive = false;
            _shell.CancelHotkeyRecording();
        };
        window.Destroying += (_, _) => OnSettingsWindowGone(window, page);
        _settingsWindow = window;
        _settingsPage = page;
        _shell.PreparePanelWindow(window, SettingsPage.WindowSize);
        Application.Current?.OpenWindow(window);
        HideCardForPanel();
    }

    /// <summary>The settings window is gone (Destroying, or the system closed it): its page lets go, the draft is dropped.</summary>
    private void OnSettingsWindowGone(Window window, Page page)
    {
        ReleasePanelPage(page);
        if (ReferenceEquals(_settingsWindow, window))
        {
            _settingsWindow = null;
            _settingsPage = null;
            _settingsActive = false;
        }

        _viewModel.CloseSettings();
    }

    /// <summary>A panel window the system closed without Destroying (Mac Catalyst): the same as when it is destroyed.</summary>
    private void OnPanelWindowClosed(Window window)
    {
        if (ReferenceEquals(window, _settingsWindow) && _settingsPage is { } settings)
        {
            OnSettingsWindowGone(window, settings);
        }
        else if (ReferenceEquals(window, _historyWindow) && _historyPage is { } history)
        {
            OnHistoryWindowGone(window, history);
        }
    }

    private void CloseSettingsWindow()
    {
        if (_settingsWindow is not { } window)
        {
            return;
        }

        ReleasePanelPage(_settingsPage);
        _settingsWindow = null;
        _settingsPage = null;
        _settingsActive = false;
        _shell.CloseWindow(window);
    }

    /// <summary>Esc in a panel window closes it; in the settings it first closes a select's list, then stops a rename or an add.</summary>
    private void OnPanelWindowDismissed(Window window)
    {
        if (ReferenceEquals(window, _settingsWindow))
        {
            if (_settingsPage?.DismissPopup() != true && !_viewModel.Settings.CancelEditing())
            {
                _viewModel.CloseSettings();
            }
        }
        else if (ReferenceEquals(window, _historyWindow) && _historyPage?.Menus.Back() != true)
        {
            _viewModel.CloseSearch();
        }
    }

    /// <summary>Registers the shortcuts when they changed; the settings show the ones another app holds.</summary>
    private void ApplyHotkeys()
    {
        var hotkeys = _state.Config.Hotkeys;
        if (!_shell.SupportsHotkeys || hotkeys == _registeredHotkeys)
        {
            return;
        }

        _registeredHotkeys = hotkeys;
        _viewModel.Settings.SetTaken(_shell.RegisterHotkeys(hotkeys));
    }

    private void OnHotkey(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.ToggleCard:
                ToggleCard();
                break;
            case HotkeyAction.NewAgent:
                _viewModel.NewAgentCommand.Execute(null);
                break;
            case HotkeyAction.History:
                ShowHistory();
                break;
        }
    }

    /// <summary>The history shortcut: opens the history, or brings its window forward when it is open.</summary>
    private void ShowHistory()
    {
        if (_viewModel.SearchInCard)
        {
            ShowCard();
        }

        if (_viewModel.Searching && _historyWindow is not null)
        {
            OpenHistoryWindow();
            return;
        }

        _viewModel.OpenSearchCommand.Execute(null);
    }
}
