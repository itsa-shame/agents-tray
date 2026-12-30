using System.Windows.Input;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Telemetry;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     Agents › Telemetry: the picked agent's switches as check boxes (the agent is the Configurations page's too), ticked
///     = off at launch, all ticked until the person unticks one. Drafted like the other pages. The Antigravity CLI has no
///     switch the tray can pass, so its page says where that choice lives instead.
/// </summary>
public sealed partial class SettingsViewModel
{
    private IReadOnlyList<TelemetryRow> _telemetryRows = [];
    private ICommand? _toggleTelemetry;

    /// <summary>The shown agent's switches.</summary>
    public IReadOnlyList<TelemetryRow> TelemetryRows
    {
        get => _telemetryRows;
        private set => SetList(ref _telemetryRows, value);
    }

    public bool HasTelemetryRows => TelemetryRows.Count > 0;

    /// <summary>The agent keeps its telemetry choice itself (the Antigravity CLI): the note shows instead of the table.</summary>
    public bool HasTelemetryNote => !HasTelemetryRows;

    public string TelemetryNote => TelemetryPage.Note(ShownLaunchAgent, T);

    private ICommand ToggleTelemetryCommand => _toggleTelemetry ??= new RelayCommand<string>(id =>
    {
        if (TelemetrySwitches.All.FirstOrDefault(item => item.Id == id) is not { } item) return;

        var shown = ShownTelemetry;
        Change(draft => draft with { Telemetry = shown.With(item, !shown.IsOff(item)) });
    });

    private TelemetryChoices ShownTelemetry => _draft.Telemetry ?? _config?.Telemetry ?? TelemetryChoices.None;

    private void UpdateTelemetry()
    {
        TelemetryRows = TelemetryPage.Rows(ShownLaunchAgent, ShownTelemetry, T, ToggleTelemetryCommand);
        Raise(nameof(HasTelemetryRows));
        Raise(nameof(HasTelemetryNote));
        Raise(nameof(TelemetryNote));
    }
}
