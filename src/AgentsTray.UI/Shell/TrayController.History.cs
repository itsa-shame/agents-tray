using AgentsTray.UI.Card;

namespace AgentsTray.UI.Shell;

/// <summary>
/// The session history: in a window of its own, centred on the screen (where the platform has one,
/// see <c>IPlatformShell.HistoryInWindow</c>), else in place of the card's content. The sessions are
/// read once per opening on a background thread.
/// </summary>
public sealed partial class TrayController
{
    private Window? _historyWindow;
    private HistoryPage? _historyPage;
    private int _historyRequest;

    private void OnSearchingChanged()
    {
        if (_viewModel.Searching)
        {
            if (_viewModel.SearchInCard)
            {
                ResizeLater();
            }
            else
            {
                OpenHistoryWindow();
            }

            _ = LoadHistoryAsync();
        }
        else if (_viewModel.SearchInCard)
        {
            ResizeLater();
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
            _shell.ShowPanelWindow(_historyWindow, HistoryPage.WindowSize);
            return;
        }

        var page = new HistoryPage(_viewModel.Search);
        var window = new Window(page) { Title = _state.Texts.SearchSessions, TitleBar = PanelTitleBars.For(_shell.Os, _state.Texts.SearchSessions, _colors) };
        window.Created += (_, _) =>
        {
            _shell.StylePanelWindow(window, _colors);
            if (_options.IsScreenshotRun)
            {
                _shell.ShowPanelWindowForCapture(window, HistoryPage.WindowSize);
                return;
            }

            _shell.ShowPanelWindow(window, HistoryPage.WindowSize);
            window.Dispatcher.Dispatch(page.FocusQuery);
        };
        window.Destroying += (_, _) =>
        {
            if (ReferenceEquals(_historyWindow, window))
            {
                _historyWindow = null;
                _historyPage = null;
            }

            _viewModel.CloseSearch();
        };
        _historyWindow = window;
        _historyPage = page;
        _shell.PreparePanelWindow(window, HistoryPage.WindowSize);
        Application.Current?.OpenWindow(window);
        if (!_options.IsScreenshotRun)
        {
            HideCard();
        }
    }

    private void CloseHistoryWindow()
    {
        if (_historyWindow is not { } window)
        {
            return;
        }

        _historyWindow = null;
        _historyPage = null;
        _shell.CloseWindow(window);
    }

    /// <summary>
    /// Reads every finished session for the search on a background thread. A result that arrives after
    /// the search was closed or opened again is dropped.
    /// </summary>
    private async Task LoadHistoryAsync()
    {
        var request = ++_historyRequest;
        var exclude = (_last?.Scan.Sessions ?? []).Select(session => session.SessionId).ToHashSet();
        var showAgent = (_last?.Agents.Count ?? 1) > 1;
        try
        {
            var data = _data;
            var history = await Task.Run(() => data.History(exclude));
            if (request == _historyRequest && _viewModel.Searching)
            {
                _viewModel.Search.Load(history, _state.Texts, DateTimeOffset.UtcNow, showAgent);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _log.Error("session history failed", error);
            if (request == _historyRequest)
            {
                _viewModel.Search.Fail(_state.Texts.ReadError);
            }
        }
    }
}
