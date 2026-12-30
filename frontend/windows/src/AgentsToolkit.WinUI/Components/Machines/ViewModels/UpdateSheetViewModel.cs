using System.ComponentModel;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     A server's update in a sheet (docs/settings-sheets/PLAN.md): why it needs one, Update, then the run's steps and
///     what it did. The run is the Machines page's own (<see cref="MachinesViewModel.UpdateRun" />), so closing the
///     sheet leaves it running and opening it again shows it; a failed update can run again.
/// </summary>
public sealed class UpdateSheetViewModel : SheetViewModel
{
    public MachinesViewModel Machines { get; }

    public override string Id => "update";

    public override string Title => Texts.Fill(T.UpdateSheetTitle, _machineName);

    /// <summary>Update until it runs; again after a failure, not after a success.</summary>
    public override string? PrimaryText =>
        Machines.UpdateRun.IsRunning || Machines.HasUpdateDone ? null : T.UpdateMachine;

    public override string PrimaryId => "machine-update-run";

    public override bool CanPrimary => Machines.CanUpdate;

    public override string CloseText => Machines.ShowsUpdate ? T.Close : T.Cancel;

    private readonly string _machineName;

    public UpdateSheetViewModel(MachinesViewModel machines, Texts texts) : base(texts)
    {
        Machines = machines;
        _machineName = machines.Selected.Name;
        machines.PropertyChanged += OnMachinesChanged;
    }

    protected override void Primary()
    {
        Machines.RunUpdateCommand.Execute(null);
    }

    protected override void OnClosing()
    {
        Machines.PropertyChanged -= OnMachinesChanged;
    }

    private void OnMachinesChanged(object? sender, PropertyChangedEventArgs e)
    {
        RaiseFrame();
    }
}
