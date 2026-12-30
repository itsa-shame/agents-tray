using AgentsToolkit.WinUI.Components.Memory;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Platform.Panels;
using AgentsToolkit.WinUI.Resources;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The memory browser in a window of its own (<c>memory-browser</c>; docs/memory-browser/PLAN.md), opened from
///     Settings › Agents › Memory: one at a time, beside the settings, which may be closed meanwhile. The pages are read
///     when it opens and again whenever it gets the focus.
/// </summary>
internal sealed partial class TrayController
{
    private MemoryBrowserViewModel? _memoryBrowser;
    private PanelWindow? _memoryWindow;

    /// <summary>Hooks the Memory page's button; called once the card's view model exists.</summary>
    private void WireMemory()
    {
        _actions.OpenMemoryBrowserWindow = OpenMemoryBrowser;
    }

    private void OpenMemoryBrowser()
    {
        if (_memoryWindow is not null)
        {
            _memoryWindow.BringForward();
            return;
        }

        var viewModel = new MemoryBrowserViewModel(_actions, _state.Texts);
        var view = new MemoryBrowserView(viewModel);
        var window = OpenPanel("memory-browser", view, _state.Texts.MemoryBrowserTitle, MemoryBrowserView.WindowSize);
        // Esc leaves the edit first, then the window; neither it nor the close button drops an edit unasked.
        window.Dismissed += (_, _) => _ = DismissMemoryBrowserAsync(window, viewModel);
        window.AppWindow.Closing += (sender, e) =>
        {
            if (!viewModel.Open.HasChanges) return;

            e.Cancel = true;
            _ = CloseMemoryBrowserAsync(window, viewModel);
        };
        window.Closed += (_, _) =>
        {
            if (!ReferenceEquals(_memoryWindow, window)) return;

            _memoryWindow = null;
            _memoryBrowser = null;
        };
        _memoryWindow = window;
        _memoryBrowser = viewModel;
        // A screenshot run shows made-up pages instead.
        if (_options.IsScreenshotRun) return;

        _ = viewModel.ReadAsync();
        window.Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated) _ = viewModel.ReadAsync();
        };
        Dispatcher.TryEnqueue(view.FocusQuery);
    }

    private static async Task DismissMemoryBrowserAsync(PanelWindow window, MemoryBrowserViewModel viewModel)
    {
        if (!viewModel.Open.IsEditing)
            window.Close();
        else if (await viewModel.MayLeaveAsync()) viewModel.Open.EndEdit();
    }

    private static async Task CloseMemoryBrowserAsync(PanelWindow window, MemoryBrowserViewModel viewModel)
    {
        if (!await viewModel.MayLeaveAsync()) return;

        viewModel.Open.EndEdit();
        window.Close();
    }

    /// <summary>A question about an edit goes over the browser while it is the active window.</summary>
    private XamlRoot? MemoryDialogRoot()
    {
        return _memoryWindow is { IsActive: true } window ? window.Content?.XamlRoot : null;
    }

    /// <summary>The language or a subscription's name changed: the open browser words its pages anew.</summary>
    private void RetextMemoryBrowser()
    {
        _memoryBrowser?.ShowTexts(_state.Texts);
        if (_memoryWindow is not null) _memoryWindow.Title = _state.Texts.MemoryBrowserTitle;
    }

    private void RestyleMemoryBrowser()
    {
        if (_memoryWindow is not { } window) return;

        window.Style(Colors);
        if (window.Content is FrameworkElement content)
            content.RequestedTheme = _view?.RequestedTheme ?? ElementTheme.Default;
    }
}
