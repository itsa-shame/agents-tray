using System.Windows.Input;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.Helpers;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page's browser profile (docs/chrome-profiles/PLAN.md): under the table, for the selected subscription
///     of this computer, the Chrome or Edge profile the tray opens for it (drafted like the rest of the page), Open
///     browser and New profile. Claude in Chrome connects to the session of the account the extension is signed in to,
///     so a Claude subscription with a profile starts with the browser tools on; for Codex and Antigravity the profile
///     is only opened. The browsers are read when the page opens and after a new profile.
/// </summary>
public sealed partial class SettingsViewModel
{
    private IReadOnlyList<SelectOption> _browserOptions = [];
    private BrowserInventory _browsers = BrowserInventory.None;
    private bool _browsersRead;
    private bool _creatingBrowserProfile;
    private bool _loadingBrowsers;

    /// <summary>A subscription of this computer is selected: a browser runs where the user sits.</summary>
    public bool ShowBrowser => SelectedTile is { MachineId: null };

    /// <summary>None, then each installed browser's profiles (Claude's rows mark where the extension is).</summary>
    public IReadOnlyList<SelectOption> BrowserOptions
    {
        get => _browserOptions;
        private set => SetList(ref _browserOptions, value);
    }

    public object SelectedBrowserOption =>
        BrowserProfileOf(SelectedTile) is { } profile ? BrowserProfilePage.KeyOf(profile) : BrowserProfilePage.None;

    /// <summary>What the profile does for the selected subscription's agent.</summary>
    public string BrowserHelp => BrowserProfilePage.Help(SelectedTile?.Agent, T);

    /// <summary>Neither Chrome nor Edge was found (once they were read).</summary>
    public bool HasNoBrowsers => ShowBrowser && _browsersRead && _browsers.Browsers.Count == 0;

    public bool CanOpenBrowser => BrowserProfileOf(SelectedTile) is not null;

    public bool CanCreateBrowserProfile => ShowBrowser && _browsers.Browsers.Count > 0 && !_creatingBrowserProfile;

    public ICommand ChooseBrowserProfileCommand { get; }
    public ICommand OpenBrowserCommand { get; }
    public ICommand NewBrowserProfileCommand { get; }

    /// <summary>The profiles the page shows: the drafted ones, else the saved ones.</summary>
    private BrowserProfiles ShownBrowsers => _draft.Browsers ?? _config?.Browsers ?? BrowserProfiles.None;

    private BrowserProfile? BrowserProfileOf(AccountRow? tile)
    {
        return tile is { MachineId: null } ? ShownBrowsers.For(tile.Key) : null;
    }

    private void ChooseBrowserProfile(string? key)
    {
        if (SelectedTile is not { MachineId: null } tile) return;

        var profile = BrowserProfilePage.ProfileOf(key);
        Change(draft => draft with { Browsers = ShownBrowsers.With(tile.Key, profile) });
    }

    private void OpenBrowser()
    {
        if (BrowserProfileOf(SelectedTile) is { } profile) _actions.OpenBrowser(profile);
    }

    /// <summary>A new profile in the browser of the chosen one (else the first found), drafted for the subscription.</summary>
    private async Task NewBrowserProfileAsync()
    {
        if (SelectedTile is not { MachineId: null } tile || _browsers.Browsers.Count == 0) return;

        var browser = BrowserProfileOf(tile) is { } chosen && _browsers.Browsers.Any(found => found.Browser == chosen.Browser)
            ? chosen.Browser
            : _browsers.Browsers[0].Browser;
        _creatingBrowserProfile = true;
        RaiseBrowser();
        try
        {
            if (await _actions.CreateBrowserProfileAsync(browser, tile.Agent, tile.Id) is { } profile)
            {
                Change(draft => draft with { Browsers = ShownBrowsers.With(tile.Key, profile) });
                RefreshBrowsers();
            }
        }
        finally
        {
            _creatingBrowserProfile = false;
            RaiseBrowser();
        }
    }

    private void RefreshBrowsers()
    {
        if (_loadingBrowsers) return;

        _ = LoadBrowsersAsync();
    }

    private async Task LoadBrowsersAsync()
    {
        _loadingBrowsers = true;
        try
        {
            _browsers = await _actions.ListBrowsersAsync();
        }
        finally
        {
            _loadingBrowsers = false;
            _browsersRead = true;
            UpdateBrowser();
        }
    }

    /// <summary>The settings closed: the browsers are read again at the next opening.</summary>
    private void ForgetBrowsers()
    {
        _browsersRead = false;
    }

    private void UpdateBrowser()
    {
        if (!_browsersRead && ShowBrowser) RefreshBrowsers();

        BrowserOptions = BrowserProfilePage.Options(_browsers, BrowserProfileOf(SelectedTile), SelectedTile?.Agent, T);
        RaiseBrowser();
        RaiseMemoryConnection();
    }

    private void RaiseBrowser()
    {
        Raise(nameof(ShowBrowser));
        Raise(nameof(SelectedBrowserOption));
        Raise(nameof(BrowserHelp));
        Raise(nameof(HasNoBrowsers));
        Raise(nameof(CanOpenBrowser));
        Raise(nameof(CanCreateBrowserProfile));
    }
}
