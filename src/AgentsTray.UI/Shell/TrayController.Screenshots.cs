using AgentsTray.Core.Design;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;
using AgentsTray.UI.Platform;

namespace AgentsTray.UI.Shell;

/// <summary>
/// <c>--screenshots &lt;folder&gt;</c>: renders the card with made-up data (DemoData) in dark and light
/// (also with the Antigravity tile selected), the session history, the settings (a page, and a search),
/// the add-subscription panel and the tray icons into PNGs for the README, then quits. Nothing is read
/// from or written to the user's data.
/// </summary>
public sealed partial class TrayController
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
            _last = _data.Load(detailed: true);
            _viewModel.Apply(_last, _state);
            _cardVisible = true;
            foreach (var (name, light) in new[] { ("dark", false), ("light", true) })
            {
                ApplyColors(new ThemeInfo(light, Transparency: false, ScreenshotAccent, light));
                _viewModel.CloseAdd();
                await CaptureAsync(Path.Combine(folder, $"card-{name}.png"));
                SelectTile("antigravity");
                await CaptureAsync(Path.Combine(folder, $"card-antigravity-{name}.png"));
                SelectTile("main");
                _viewModel.OpenSearchCommand.Execute(null);
                await CaptureHistoryAsync(Path.Combine(folder, $"history-{name}.png"));
                _viewModel.CloseSearch();
                _viewModel.OpenSettings();
                SelectSettingsPage(SettingsPageId.Agents);
                await CaptureSettingsAsync(Path.Combine(folder, $"settings-{name}.png"));
                _viewModel.Settings.Query = "folder";
                await CaptureSettingsAsync(Path.Combine(folder, $"settings-search-{name}.png"));
                _viewModel.CloseSettings();
                _viewModel.StartAddCommand.Execute(null);
                await CaptureAsync(Path.Combine(folder, $"add-subscription-{name}.png"));
                _viewModel.CloseAdd();
            }

            _state.UpdateConfig(_state.Config with { Language = Language.Ru });
            _viewModel.Apply(_data.Load(detailed: true), _state);
            ApplyColors(new ThemeInfo(false, Transparency: false, ScreenshotAccent, false));
            await CaptureAsync(Path.Combine(folder, "card-ru.png"));
            _log.Info("screenshots saved to " + folder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or NotImplementedException)
        {
            _log.Error("screenshots failed", error);
        }
        finally
        {
            Application.Current?.Quit();
        }
    }

    private void SelectSettingsPage(SettingsPageId page) =>
        _viewModel.Settings.Nav.FirstOrDefault(item => item.Page == page)?.Select.Execute(page);

    private void SelectTile(string id) =>
        _viewModel.Accounts.FirstOrDefault(item => item.Row.Id == id)?.Commands.SelectAccount.Execute(id);

    /// <summary>Shows the card off-screen at its size, corrects the size once by what the layout really got, then captures it.</summary>
    private async Task CaptureAsync(string path)
    {
        await Task.Delay(LayoutDelay);
        var size = CardSize();
        _shell.ShowCardForCapture(_window!, size);
        await Task.Delay(LayoutDelay);
        var error = _wantedSurfaceHeight - _page!.Surface.Height;
        if (Math.Abs(error) >= 1)
        {
            _shell.ShowCardForCapture(_window!, new Size(size.Width, size.Height + error));
            await Task.Delay(LayoutDelay);
        }

        await SaveAsync(_page.Surface, path);
    }

    /// <summary>The history window where it has one (opened off-screen), else the card showing it.</summary>
    private async Task CaptureHistoryAsync(string path)
    {
        if (_viewModel.SearchInCard)
        {
            await CaptureAsync(path);
            return;
        }

        await Task.Delay(LayoutDelay * 2);
        var page = _historyPage ?? throw new InvalidOperationException("The history window did not open.");
        await SaveAsync(page.Surface, path);
    }

    /// <summary>The settings window where it has one (opened off-screen), else the card showing them.</summary>
    private async Task CaptureSettingsAsync(string path)
    {
        if (_viewModel.SearchInCard)
        {
            await CaptureAsync(path);
            return;
        }

        await Task.Delay(LayoutDelay * 2);
        var page = _settingsPage ?? throw new InvalidOperationException("The settings window did not open.");
        await SaveAsync(page.Surface, path);
    }

    private static async Task SaveAsync(VisualElement element, string path)
    {
        var shot = await element.CaptureAsync()
            ?? throw new InvalidOperationException("The platform returned no screenshot.");
        await using var file = File.Create(path);
        await shot.CopyToAsync(file, ScreenshotFormat.Png);
    }
}
