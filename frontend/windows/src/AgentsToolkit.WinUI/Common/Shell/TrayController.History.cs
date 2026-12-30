using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.History;
using AgentsToolkit.WinUI.Components.Menus;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Platform.Panels;
using AgentsToolkit.WinUI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The session history in a window of its own, centred on the tray's screen. The sessions are read once per opening;
///     a result that arrives after the window closed or opened again is dropped.
/// </summary>
internal sealed partial class TrayController
{
    /// <summary>The finished sessions per agent the history window searches.</summary>
    private const int HistorySessions = 500;

    private int _historyRequest;
    private HistoryView? _historyView;
    private PanelWindow? _historyWindow;

    /// <summary>Hooks the history's requests; called once the card exists.</summary>
    private void WireHistory()
    {
        _viewModel.SearchingChanged += (_, _) => OnSearchingChanged();
        _viewModel.SearchShownAgain += (_, _) => OpenHistoryWindow();
        _viewModel.Search.TabMenuRequested += (_, folder) =>
        {
            if (_historyView is null) return;

            var history = _state.Config.History;
            CardMenus.Show(TrayMenus.HistoryTab(_state.Texts, _viewModel.Search.IsPinned(folder),
                    () => _actions.SetHistoryFolders(history.IsPinned(folder) ? history.Unpin(folder) : history.Pin(folder)),
                    () => _actions.SetHistoryFolders(history.Hide(folder)),
                    () => ShowSettingsPage(SettingsPageId.History)),
                _historyView, _historyView.LastPointer);
        };
    }

    private void OnSearchingChanged()
    {
        if (_viewModel.Searching)
        {
            OpenHistoryWindow();
            _ = LoadHistoryAsync();
        }
        else
        {
            CloseHistoryWindow();
        }
    }

    /// <summary>Opens the window (or brings it forward) and lets the card go.</summary>
    private void OpenHistoryWindow()
    {
        if (_historyWindow is not null)
        {
            _historyWindow.BringForward();
            HideCardForPanel();
            return;
        }

        var view = new HistoryView(_viewModel.Search);
        var window = new PanelWindow(view, _state.Texts.SearchSessions, _trayArea, _logger);
        OpenWindows.Register("history", window);
        window.Style(Colors);
        view.RequestedTheme = _view?.RequestedTheme ?? Microsoft.UI.Xaml.ElementTheme.Default;
        window.Dismissed += (_, _) => _viewModel.CloseSearch();
        window.Closed += (_, _) => OnHistoryWindowGone(window);
        _historyWindow = window;
        _historyView = view;
        if (_options.IsScreenshotRun)
        {
            window.ShowForCapture(HistoryView.WindowSize);
            return;
        }

        window.Show(HistoryView.WindowSize);
        Dispatcher.TryEnqueue(view.FocusQuery);
        HideCardForPanel();
    }

    /// <summary>The history window closed (its close button, Esc): the search closes with it.</summary>
    private void OnHistoryWindowGone(PanelWindow window)
    {
        if (!ReferenceEquals(_historyWindow, window)) return;

        _historyWindow = null;
        _historyView = null;
        _viewModel.CloseSearch();
    }

    private void CloseHistoryWindow()
    {
        if (_historyWindow is not { } window) return;

        _historyWindow = null;
        _historyView = null;
        window.Close();
    }

    /// <summary>A panel window that opens, or comes forward again, lets the card go (not while taking screenshots).</summary>
    private void HideCardForPanel()
    {
        if (!_options.IsScreenshotRun) HideCard();
    }

    /// <summary>Reads every finished session for the search; a late result for a closed or reopened search is dropped.</summary>
    private async Task LoadHistoryAsync()
    {
        var request = ++_historyRequest;
        var exclude = (_last?.Sessions ?? []).Select(session => session.SessionId).ToHashSet();
        var showAgent = (_last?.Installed.Count ?? 1) > 1;
        try
        {
            var history = await _backend.Sessions.HistoryAsync(exclude, HistorySessions);
            if (request == _historyRequest && _viewModel.Searching)
                _viewModel.Search.Load(history, _state.Texts, DateTimeOffset.UtcNow, showAgent);
        }
        catch (Exception error) when (error is BackendException or InvalidOperationException)
        {
            _logger.LogError(error, "session history failed");
            if (request == _historyRequest) _viewModel.Search.Fail(_state.Texts.ReadError);
        }
    }
}
