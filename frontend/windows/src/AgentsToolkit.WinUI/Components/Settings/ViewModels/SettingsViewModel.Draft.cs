using System.Windows.Input;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The settings' draft, like an IDE's: choices (language, default subscription, folder, terminal, shortcuts)
///     wait in a <see cref="SettingsDraft" /> until Apply or OK saves them all at once; Cancel and closing drop
///     them. The pages show the saved settings with the draft over them. A saved draft stays over the saved
///     settings until they say the same (<see cref="Apply" /> narrows it at each change of the state), so a page never
///     shows the old value between Apply and the backend's answer.
/// </summary>
public sealed partial class SettingsViewModel
{
    private SettingsDraft _draft = SettingsDraft.None;

    /// <summary>What Apply sent and the saved settings do not show yet; the draft holds it as well.</summary>
    private SettingsDraft _applying = SettingsDraft.None;

    /// <summary>Something new is drafted and nothing blocks saving it: Apply is enabled.</summary>
    public bool CanApply => ((!_draft.IsEmpty && _draft != _applying) || _serverVersions.Count > 0) && CanSave;

    /// <summary>Nothing blocks saving the draft (a chosen IDE without the tray's plugin does): OK is enabled.</summary>
    public bool CanSave => MethodBlockedBy is null;

    /// <summary>Saves the draft and closes.</summary>
    public ICommand OkCommand { get; }

    /// <summary>Saves the draft and stays open.</summary>
    public ICommand ApplyCommand { get; }

    /// <summary>The default tile's subscription key as saved (the card marks it); the draft's choice is compared with it.</summary>
    private string? SavedDefaultId => _tiles.FirstOrDefault(tile => tile.IsDefault)?.Key;

    /// <summary>The default tile the pages show: the drafted one, else the saved one.</summary>
    private string? ShownDefaultId => _draft.Default?.Id ?? SavedDefaultId;

    /// <summary>The shortcuts the page shows: the drafted set, else the saved one.</summary>
    private Hotkeys ShownHotkeys => _draft.Hotkeys ?? _config?.Hotkeys ?? Hotkeys.None;

    /// <summary>A choice on a page: goes into the draft (a change back to the saved value leaves it).</summary>
    private void Change(Func<SettingsDraft, SettingsDraft> change)
    {
        var changed = change(_draft);
        _draft = _config is { } config ? changed.Against(config, SavedDefaultId) : changed;
        ShowSettings();
    }

    private async Task ChooseFolderAsync()
    {
        if (await _actions.PickFolderAsync() is { } folder)
            Change(draft => draft with { Folder = new FolderPin(folder) });
    }

    /// <summary>
    ///     OK / Apply: a recording in progress stops, then the draft is saved. The pages keep showing it until the saved
    ///     settings say the same; installs and freezes are shown by their own scans.
    /// </summary>
    private void ApplyDraft()
    {
        if (!CanSave) return;

        StopRecording();
        var draft = _draft;
        var servers = _serverVersions;
        _draft = draft with { Versions = null };
        _applying = _draft;
        _serverVersions = new Dictionary<string, VersionChoices>();
        if (!draft.IsEmpty) _ = SaveDraftAsync(draft, _applying);

        // A server's choices are its own settings: written there, each with the call that changes it.
        foreach (var (machine, choices) in servers) _ = ApplyServerVersionsAsync(machine, choices);

        if (draft.Versions is { Freezes.Count: > 0 } versions)
            // Shown as applied at once; read back from the agents' files once written.
            _ = ApplyFreezesAsync(versions);
        else if (draft.Versions is not null) RescanVersionsNow();

        ShowSettings();
    }

    /// <summary>
    ///     The draft saved. Refused, what it sent stays drafted with Apply enabled again; saved, the state's next change
    ///     (or the one that came first) takes it out of the draft.
    /// </summary>
    private async Task SaveDraftAsync(SettingsDraft draft, SettingsDraft sent)
    {
        var saved = await _actions.ApplySettingsAsync(draft);
        if (_applying != sent) return;

        if (!saved) _applying = SettingsDraft.None;
        else if (_config is { } config) Narrow(config);
        ShowSettings();
    }

    /// <summary>The draft and what Apply sent without what the saved settings already say.</summary>
    private void Narrow(AppConfig config)
    {
        _draft = _draft.Against(config, SavedDefaultId);
        _applying = _applying.Against(config, SavedDefaultId);
    }

    /// <summary>A server's drafted installs and freezes written there, then its installs read again.</summary>
    private async Task ApplyServerVersionsAsync(string machineId, VersionChoices choices)
    {
        await _actions.ApplyServerVersionsAsync(machineId, choices);
        if (ShownVersionMachine == machineId) RescanVersionsNow();
    }
}
