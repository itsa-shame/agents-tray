using System.Windows.Input;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The settings' draft, like an IDE's: choices (language, default subscription, folder, terminal, shortcuts)
///     wait in a <see cref="SettingsDraft" /> until Apply or OK saves them all at once; Cancel and closing drop
///     them. The pages show the saved settings with the draft over them.
/// </summary>
public sealed partial class SettingsViewModel
{
    private SettingsDraft _draft = SettingsDraft.None;

    /// <summary>Something is drafted and nothing blocks saving it: Apply is enabled.</summary>
    public bool CanApply => (!_draft.IsEmpty || _serverVersions.Count > 0) && CanSave;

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

    /// <summary>OK / Apply: a recording in progress stops, then the draft is saved and the pages show the saved settings.</summary>
    private void ApplyDraft()
    {
        if (!CanSave) return;

        StopRecording();
        var draft = _draft;
        var servers = _serverVersions;
        _draft = SettingsDraft.None;
        _serverVersions = new Dictionary<string, VersionChoices>();
        if (!draft.IsEmpty) _actions.ApplySettings(draft);

        // A server's choices are its own settings: written there, each with the call that changes it.
        foreach (var (machine, choices) in servers) _ = ApplyServerVersionsAsync(machine, choices);

        if (draft.Versions is { Freezes.Count: > 0 } versions)
            // Shown as applied at once; read back from the agents' files once written.
            _ = ApplyFreezesAsync(versions);
        else if (draft.Versions is not null) RescanVersionsNow();

        ShowSettings();
    }

    /// <summary>A server's drafted installs and freezes written there, then its installs read again.</summary>
    private async Task ApplyServerVersionsAsync(string machineId, VersionChoices choices)
    {
        await _actions.ApplyServerVersionsAsync(machineId, choices);
        if (ShownVersionMachine == machineId) RescanVersionsNow();
    }
}
