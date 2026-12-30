using AgentsToolkit.Protocol;
using AgentsToolkit.UI.Components.History;
using AgentsToolkit.UI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.UI.Common.Shell;

/// <summary>
///     The session history: in a window of its own, centred on the screen (where the platform has one,
///     see <c>IPlatformShell.HistoryInWindow</c>), else in place of the card's content. The sessions are
///     read once per opening on a background thread.
/// </summary>
public sealed partial class TrayController
{
    /// <summary>The finished sessions per agent the history window searches.</summary>
    private const int HistorySessions = 500;

    private HistoryPage? _historyPage;
    private int _historyRequest;
    private Window? _historyWindow;

    private void OnSearchingChanged()
    {
        if (_viewModel.Searching)
        {
            if (_viewModel.SearchInCard)
                ResizeLater();
            else
                OpenHistoryWindow();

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
            HideCardForPanel();
            return;
        }

        var page = new HistoryPage(_viewModel.Search);
        var window = new Window(page)
        {
            Title = _state.Texts.SearchSessions,
            TitleBar = PanelTitleBars.For(_shell.Os, _state.Texts.SearchSessions, Colors)
        };
        window.Created += (_, _) =>
        {
            _shell.StylePanelWindow(window, Colors);
            if (_options.IsScreenshotRun)
            {
                _shell.ShowPanelWindowForCapture(window, HistoryPage.WindowSize);
                return;
            }

            _shell.ShowPanelWindow(window, HistoryPage.WindowSize);
            window.Dispatcher.Dispatch(page.FocusQuery);
        };
        window.Destroying += (_, _) => OnHistoryWindowGone(window, page);
        _historyWindow = window;
        _historyPage = page;
        _shell.PreparePanelWindow(window, HistoryPage.WindowSize);
        Application.Current?.OpenWindow(window);
        HideCardForPanel();
    }

    /// <summary>The history window is gone (Destroying, or the system closed it): its page lets go, the search closes.</summary>
    private void OnHistoryWindowGone(Window window, Page page)
    {
        ReleasePanelPage(page);
        if (ReferenceEquals(_historyWindow, window))
        {
            _historyWindow = null;
            _historyPage = null;
        }

        _viewModel.CloseSearch();
    }

    /// <summary>A panel window that opens, or comes forward again, lets the card go (not while taking screenshots).</summary>
    private void HideCardForPanel()
    {
        if (!_options.IsScreenshotRun) HideCard();
    }

    private void CloseHistoryWindow()
    {
        if (_historyWindow is not { } window) return;

        ReleasePanelPage(_historyPage);
        _historyWindow = null;
        _historyPage = null;
        _shell.CloseWindow(window);
    }

    /// <summary>
    ///     Detaches a closed panel window's page from the shared view model. On GTK a closed window's page stayed alive with
    ///     its bindings, and the next window's text box on the same property traded the text with the old one forever: typing
    ///     in a configuration's variable hung the app at 100 % CPU (KNOWN-ISSUES L7), as the history once did.
    /// </summary>
    private static void ReleasePanelPage(Page? page)
    {
        if (page is not null) page.BindingContext = null;
    }

    /// <summary>
    ///     Reads every finished session for the search on a background thread. A result that arrives after
    ///     the search was closed or opened again is dropped.
    /// </summary>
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