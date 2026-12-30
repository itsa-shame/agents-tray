using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>The global shortcuts: registered whenever they change, and what each one does.</summary>
internal sealed partial class TrayController
{
    /// <summary>Registers the shortcuts when they changed; the settings show the ones another app holds.</summary>
    private void ApplyHotkeys()
    {
        var hotkeys = _state.Config.Hotkeys;
        if (hotkeys == _registeredHotkeys) return;

        _registeredHotkeys = hotkeys;
        _viewModel.Settings.SetTaken(_shell.RegisterHotkeys(hotkeys));
    }

    private void OnHotkey(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.ToggleCard:
                ToggleCard();
                break;
            case HotkeyAction.NewAgent:
                _viewModel.NewAgentCommand.Execute(null);
                break;
            case HotkeyAction.History:
                // Open, or forward again when it is open already (the view model raises SearchShownAgain).
                _viewModel.OpenSearchCommand.Execute(null);
                break;
        }
    }
}
