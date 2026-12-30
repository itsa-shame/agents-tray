using System.Windows.Input;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     After a subscription of this computer is added (docs/chrome-profiles/PLAN.md): its browser profile, chosen among
///     Chrome's and Edge's or made new (Claude's with the extension's store page). Done saves the choice; closing the
///     window skips it, and Settings › Subscriptions has it later. A server's subscription closes the window as before.
/// </summary>
public sealed partial class AddSubscriptionViewModel
{
    private string _addedName = "";
    private IReadOnlyList<SelectOption> _browserOptions = [];
    private BrowserProfile? _browserProfile;
    private BrowserInventory _browsers = BrowserInventory.None;
    private bool _browsersRead;
    private bool _creatingBrowserProfile;

    public bool ShowBrowserForm => Form == SubscriptionForm.Browser;

    /// <summary>"Choose a browser profile for Work, …"</summary>
    public string BrowserIntro => Texts.Fill(T.BrowserStepIntro, _addedName);

    public string BrowserHelp => BrowserProfilePage.Help(Agent, T);

    public IReadOnlyList<SelectOption> BrowserOptions
    {
        get => _browserOptions;
        private set => SetList(ref _browserOptions, value);
    }

    public object SelectedBrowserOption =>
        _browserProfile is { } profile ? BrowserProfilePage.KeyOf(profile) : BrowserProfilePage.None;

    public bool HasNoBrowsers => _browsersRead && _browsers.Browsers.Count == 0;

    public bool CanCreateBrowserProfile => _browsers.Browsers.Count > 0 && !_creatingBrowserProfile;

    public ICommand ChooseBrowserProfileCommand { get; }
    public ICommand NewBrowserProfileCommand { get; }

    /// <summary>The subscription <paramref name="name" /> was added here: its browser profile next.</summary>
    private void StartBrowserForm(string name)
    {
        _addedName = name;
        _browserProfile = null;
        Form = SubscriptionForm.Browser;
        _ = LoadBrowsersAsync();
        RaiseBrowserForm();
    }

    private async Task LoadBrowsersAsync()
    {
        _browsers = await _actions.ListBrowsersAsync();
        _browsersRead = true;
        RaiseBrowserForm();
    }

    private void ChooseBrowserProfile(string? key)
    {
        _browserProfile = BrowserProfilePage.ProfileOf(key);
        RaiseBrowserForm();
    }

    /// <summary>A new profile in the chosen profile's browser (else the first found), chosen for the subscription.</summary>
    private async Task NewBrowserProfileAsync()
    {
        if (!CanCreateBrowserProfile || !ShowBrowserForm) return;

        var browser = _browserProfile is { } chosen && _browsers.Browsers.Any(found => found.Browser == chosen.Browser)
            ? chosen.Browser
            : _browsers.Browsers[0].Browser;
        _creatingBrowserProfile = true;
        RaiseBrowserForm();
        try
        {
            // Named after the subscription's id (AgentsToolkit-<id>), as Settings › Subscriptions does.
            var account = _actions.LocalAccountId(Agent, _addedName) ?? _addedName;
            if (await _actions.CreateBrowserProfileAsync(browser, Agent, account) is { } profile)
            {
                _browserProfile = profile;
                _browsers = await _actions.ListBrowsersAsync();
            }
        }
        finally
        {
            _creatingBrowserProfile = false;
            RaiseBrowserForm();
        }
    }

    /// <summary>Done: the chosen profile saved for the subscription, then the window closes.</summary>
    private void FinishBrowserForm()
    {
        if (_browserProfile is { } profile) _actions.SetBrowserProfile(Agent, _addedName, profile);
        RequestClose();
    }

    private void RaiseBrowserForm()
    {
        BrowserOptions = BrowserProfilePage.Options(_browsers, _browserProfile, Agent, T);
        Raise(nameof(ShowBrowserForm));
        Raise(nameof(BrowserIntro));
        Raise(nameof(BrowserHelp));
        Raise(nameof(SelectedBrowserOption));
        Raise(nameof(HasNoBrowsers));
        Raise(nameof(CanCreateBrowserProfile));
        RaiseButtons();
    }
}
