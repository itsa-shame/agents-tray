using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>A step in the Add machine window's header: its number and name, the current one strong, the done ones checked.</summary>
public sealed record AddStepItem(AddMachineStep Step, string Name, bool IsCurrent, bool IsDone)
{
    public string Number => ((int)Step + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public bool IsAhead => !IsCurrent && !IsDone;

    /// <summary>The control id: <c>add-machine-step:Server</c> (docs/testing/harness/ui-ids.md).</summary>
    public string Id => "add-machine-step:" + Step;
}
