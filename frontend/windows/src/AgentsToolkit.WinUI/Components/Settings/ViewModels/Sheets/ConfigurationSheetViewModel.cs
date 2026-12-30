using System.Windows.Input;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;

/// <summary>
///     A launch configuration in a sheet (docs/settings-sheets/PLAN.md): Start (a new one: empty or one of the agent's
///     presets, then its name; an edited one: its name), Flags, Variables, Check (the command line it adds, its problems,
///     what the tray sets itself). The editors are the settings' own and draft every change as the page did; Cancel
///     takes the draft back to what it was when the sheet opened, Add / Done keeps it (OK / Apply save it). An edited
///     configuration's steps can be visited in any order; a new one's are walked with Back and Next.
/// </summary>
public sealed class ConfigurationSheetViewModel : SheetViewModel
{
    /// <summary>A new configuration (Add), or one that exists (Done).</summary>
    public bool IsNew { get; }

    /// <summary>A new one's starts: "Empty", then the agent's presets with their flags; the picked one is checked.</summary>
    public IReadOnlyList<ConfigStartRow> StartRows
    {
        get => _startRows;
        private set => SetList(ref _startRows, value);
    }

    public bool IsStartStep => _step == StartAt;

    public bool IsFlagsStep => _step == FlagsAt;

    public bool IsVariablesStep => _step == VariablesAt;

    public bool IsCheckStep => _step == CheckAt;

    public override string Id => "config";

    public override string Title => IsNew ? T.NewConfigurationTitle : Texts.Fill(T.EditConfigurationTitle, _name());

    public override IReadOnlyList<SheetStep> Steps => Path(
    [
        ("Start", IsNew ? T.ConfigStepStart : T.ConfigStepName),
        ("Flags", T.ConfigStepFlags),
        ("Variables", T.ConfigStepVariables),
        ("Check", T.ConfigStepCheck)
    ], _step, IsNew ? null : _go);

    public override bool CanGoBack => _step > StartAt;

    public override string? PrimaryText => !IsCheckStep ? T.Next : IsNew ? T.ConfigAdd : T.ConfigDone;

    public override string PrimaryId => IsCheckStep ? "config-done" : "sheet-next";

    /// <summary>A name is needed to go on; Add / Done keeps the configuration even with problems (they show on Check).</summary>
    public override bool CanPrimary => IsCheckStep || _name().Trim().Length > 0;

    private const int StartAt = 0;
    private const int FlagsAt = 1;
    private const int VariablesAt = 2;
    private const int CheckAt = 3;
    private static readonly string[] StepKeys = ["Start", "Flags", "Variables", "Check"];
    private readonly ICommand _choose;
    private readonly ICommand _go;
    private readonly Func<string> _name;
    private readonly Action _restore;
    private readonly Action<string> _startFrom;
    private readonly IReadOnlyList<SelectOption> _starts;
    private bool _kept;
    private string? _start;
    private IReadOnlyList<ConfigStartRow> _startRows = [];
    private int _step = StartAt;

    /// <param name="starts">A new one's starts (value: the empty one's or a preset's id); empty for an edited one.</param>
    /// <param name="start">The start picked as the sheet opens; null for an edited one.</param>
    /// <param name="startFrom">Replaces the drafted new configuration with one from another start.</param>
    /// <param name="restore">Takes the draft back to what it was when the sheet opened.</param>
    /// <param name="name">The configuration's name as typed.</param>
    public ConfigurationSheetViewModel(Texts texts, IReadOnlyList<SelectOption> starts, string? start,
        Action<string> startFrom, Action restore, Func<string> name) : base(texts)
    {
        IsNew = start is not null;
        _starts = starts;
        _start = start;
        _startFrom = startFrom;
        _restore = restore;
        _name = name;
        _choose = new RelayCommand<string>(ChooseStart);
        _go = new RelayCommand<string>(key => GoTo(Array.IndexOf(StepKeys, key)));
        ShowStarts();
    }

    /// <summary>The configuration changed in the settings (a name typed, a flag added): the frame follows.</summary>
    public void Refresh()
    {
        RaiseFrame();
    }

    protected override void Primary()
    {
        if (!IsCheckStep)
        {
            GoTo(_step + 1);
            return;
        }

        _kept = true;
        Close();
    }

    protected override void Back()
    {
        GoTo(_step - 1);
    }

    protected override void OnClosing()
    {
        if (!_kept) _restore();
    }

    protected override void OnTexts()
    {
        ShowStarts();
    }

    private void ChooseStart(string start)
    {
        if (!IsNew || start == _start) return;

        _start = start;
        _startFrom(start);
        ShowStarts();
        RaiseFrame();
    }

    private void ShowStarts()
    {
        StartRows = _starts.Select(option => new ConfigStartRow((string)option.Value, option.Text,
            (string)option.Value == _start, _choose)).ToList();
    }

    private void GoTo(int step)
    {
        if (step < StartAt || step > CheckAt) return;

        _step = step;
        Raise(nameof(IsStartStep));
        Raise(nameof(IsFlagsStep));
        Raise(nameof(IsVariablesStep));
        Raise(nameof(IsCheckStep));
        RaiseFrame();
    }
}
