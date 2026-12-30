using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Common.Shell.Demo;
using AgentsToolkit.WinUI.Components.Settings;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Design;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     <c>--screenshots &lt;folder&gt;</c>: renders the card with made-up data (the backend's demo) in dark and light (also
///     with the Antigravity tile selected), the session history, the settings (the subscriptions, tiles, history, launch
///     method, versions and configurations pages, and a search) and the tray icons into PNGs for the README, and remote
///     agents' screens over made-up servers (remote-*.png and the Add subscription window, docs/remote-agents/ui.md), then
///     quits. The windows open off-screen; nothing is read from or written to the user's data. The MAUI client's card-tip
///     image is left out: WinUI shows a session's tip as a tooltip outside the card.
/// </summary>
internal sealed partial class TrayController
{
    private static readonly Rgba ScreenshotAccent = new(0, 120, 212);
    private static readonly TimeSpan LayoutDelay = TimeSpan.FromMilliseconds(600);

    private async Task RunScreenshotsAsync()
    {
        var folder = _options.ScreenshotFolder!;
        try
        {
            Directory.CreateDirectory(folder);
            IconPreview.Save(folder);
            _last = await _backend.Sessions.ScanAsync(new SessionsQuery(true));
            await RefreshLaunchAppsAsync();
            _viewModel.Apply(_last, _state);
            _cardVisible = true;
            _viewModel.Direction = _card!.Direction();
            foreach (var (name, light) in new[] { ("dark", false), ("light", true) })
            {
                ApplyColors(new ThemeInfo(light, false, ScreenshotAccent, light));
                await CaptureCardAsync(Path.Combine(folder, $"card-{name}.png"));
                SelectTile("antigravity");
                await CaptureCardAsync(Path.Combine(folder, $"card-antigravity-{name}.png"));
                SelectTile("main");
                _viewModel.OpenSearchCommand.Execute(null);
                await CapturePanelAsync(() => _historyView, Path.Combine(folder, $"history-{name}.png"));
                _viewModel.CloseSearch();
                _viewModel.OpenSettings();
                await CaptureSettingsPageAsync(SettingsPageId.Subscriptions, Path.Combine(folder, $"settings-{name}.png"));
                await CaptureSettingsPageAsync(SettingsPageId.Tiles, Path.Combine(folder, $"settings-tiles-{name}.png"));
                await CaptureSettingsPageAsync(SettingsPageId.History, Path.Combine(folder, $"settings-history-{name}.png"));
                await CaptureSettingsPageAsync(SettingsPageId.Folders, Path.Combine(folder, $"settings-folders-{name}.png"));
                await CaptureSettingsPageAsync(SettingsPageId.Method, Path.Combine(folder, $"settings-method-{name}.png"));
                _viewModel.Settings.TokenRows.FirstOrDefault()?.Select.Execute(_viewModel.Settings.TokenRows[0].Id);
                await CaptureSettingsPageAsync(SettingsPageId.Mcp, Path.Combine(folder, $"settings-mcp-{name}.png"));
                _viewModel.Settings.EditTokenCommand.Execute(null);
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-token-sheet-{name}.png"));
                _viewModel.Settings.Sheet?.Close();
                SelectSettingsPage(SettingsPageId.Versions);
                await Task.Delay(LayoutDelay);
                _viewModel.Settings.ChooseTargetVersionCommand.Execute("2.1.330");
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-versions-{name}.png"));
                _viewModel.Settings.OpenSwitchCommand.Execute(null);
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-switch-sheet-{name}.png"));
                _viewModel.Settings.Sheet?.Close();
                SelectSettingsPage(SettingsPageId.Configurations);
                await Task.Delay(LayoutDelay);
                _viewModel.Settings.ConfigRows.FirstOrDefault(row => row.Id == "plan")?.Select.Execute("plan");
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-configurations-{name}.png"));
                // The configuration's sheet on its flags.
                _viewModel.Settings.EditConfigCommand.Execute(null);
                _viewModel.Settings.Sheet?.PrimaryCommand.Execute(null);
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-configuration-sheet-{name}.png"));
                _viewModel.Settings.Sheet?.Close();
                SelectSettingsPage(SettingsPageId.Memory);
                // After the page's own read of the demo backend, which keeps no store.
                await _viewModel.Settings.Memory.ReadAsync();
                _viewModel.Settings.Memory.Show(DemoMemory.Running(_state.Info.DataDir));
                await Task.Delay(LayoutDelay);
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-memory-{name}.png"));
                await CaptureMemoryBrowserAsync(folder, name);
                await CaptureToolkitAsync(folder, name);
                _viewModel.Settings.Query = "folder";
                await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-search-{name}.png"));
                _viewModel.CloseSettings();
                await CaptureRemoteAsync(folder, name, !light);
            }

            await _backend.Settings.SetLanguageAsync(Language.Ru);
            _viewModel.Apply(await _backend.Sessions.ScanAsync(new SessionsQuery(true)), _state);
            ApplyColors(new ThemeInfo(false, false, ScreenshotAccent, false));
            await CaptureCardAsync(Path.Combine(folder, "card-ru.png"));
            await CaptureRemoteAsync(folder, "ru", false);
            _logger.LogInformation("screenshots saved to {Folder}", folder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException
                                          or BackendException)
        {
            _logger.LogError(error, "screenshots failed");
        }
        finally
        {
            Exit();
        }
    }

    /// <summary>The memory browser's window over made-up pages, one of them open on what its last version changed.</summary>
    private async Task CaptureMemoryBrowserAsync(string folder, string name)
    {
        OpenMemoryBrowser();
        if (_memoryBrowser is not { } browser || _memoryWindow is not { } window) return;

        var pages = DemoMemory.Pages(DateTimeOffset.Now);
        browser.Show(pages);
        browser.Rows[0].IsSelected = true;
        browser.Open.Begin(pages[0]);
        browser.Open.ShowText(DemoMemory.Text(pages[0]));
        await CapturePanelAsync(() => window.Content as Microsoft.UI.Xaml.FrameworkElement,
            Path.Combine(folder, $"memory-browser-{name}.png"));
        window.Close();
    }

    /// <summary>The Toolkit page over the made-up toolkit, then its conflict open in the sheet with a variant chosen.</summary>
    private async Task CaptureToolkitAsync(string folder, string name)
    {
        SelectSettingsPage(SettingsPageId.Toolkit);
        // After the page's own read of the demo backend, which keeps no toolkit.
        await _viewModel.Settings.Toolkit.ReadAsync();
        // The page's own reads of the demo backend (the toolkit, then its empty history) land before the made-up facts.
        await Task.Delay(LayoutDelay);
        var now = DateTimeOffset.Now;
        _viewModel.Settings.Toolkit.Show(DemoToolkit.On(now));
        await Task.Delay(LayoutDelay);
        _viewModel.Settings.Toolkit.ShowHistory(DemoToolkitHistory.Page(now));
        await Task.Delay(LayoutDelay);
        await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-toolkit-{name}.png"));
        _viewModel.Settings.Toolkit.ResolveCommand.Execute(null);
        if (_viewModel.Settings.Sheet is ToolkitMergeSheetViewModel sheet)
            sheet.Conflicts.FirstOrDefault()?.Variants.FirstOrDefault()?.ChooseCommand.Execute(null);
        await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-toolkit-sheet-{name}.png"));
        _viewModel.Settings.Sheet?.Close();
        await CaptureToolkitHistoryAsync(folder, name, now);
    }

    /// <summary>The history's sheet over the made-up history, its newest change open.</summary>
    private async Task CaptureToolkitHistoryAsync(string folder, string name, DateTimeOffset now)
    {
        _viewModel.Settings.Toolkit.AllChangesCommand.Execute(null);
        await Task.Delay(LayoutDelay);
        if (_viewModel.Settings.Sheet is ToolkitHistorySheetViewModel history)
        {
            history.ShowPage(DemoToolkitHistory.Page(now));
            history.ShowChange(DemoToolkitHistory.Change(now));
        }

        await Task.Delay(LayoutDelay);
        await CapturePanelAsync(() => _settingsView, Path.Combine(folder, $"settings-toolkit-history-{name}.png"));
        _viewModel.Settings.Sheet?.Close();
    }

    private async Task CaptureSettingsPageAsync(SettingsPageId page, string path)
    {
        SelectSettingsPage(page);
        await CapturePanelAsync(() => _settingsView, path);
    }

    private void SelectSettingsPage(SettingsPageId page)
    {
        _viewModel.Settings.Nav.FirstOrDefault(item => item.Page == page)?.Select.Execute(page);
    }

    private void SelectTile(string id)
    {
        _viewModel.Accounts.FirstOrDefault(item => item.Row.Id == id)?.Commands.SelectAccount.Execute(id);
    }

    /// <summary>Shows the card off-screen at the size its content wants, then captures its surface.</summary>
    private async Task CaptureCardAsync(string path)
    {
        await Task.Delay(LayoutDelay);
        _card!.ShowForCapture(CardSize());
        await Task.Delay(LayoutDelay);
        await ElementCapture.SaveAsync(_view!.SurfaceElement, path);
    }

    /// <summary>A panel window's content (opened off-screen by the controller in a screenshot run) once it is laid out.</summary>
    private async Task CapturePanelAsync(Func<Microsoft.UI.Xaml.UIElement?> content, string path)
    {
        await Task.Delay(LayoutDelay * 2);
        var view = content() ?? throw new InvalidOperationException("The panel window did not open.");
        // A settings page fits its window (docs/design.md): the made-up data is about what a person has.
        if (view is SettingsView { HiddenHeight: > 0 } settings)
            _logger.LogWarning("{File}: {Height:F0} px of the page are outside the window", Path.GetFileName(path),
                settings.HiddenHeight);

        await ElementCapture.SaveAsync(view, path);
    }
}
