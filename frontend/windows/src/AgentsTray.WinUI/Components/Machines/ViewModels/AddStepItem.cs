using AgentsTray.WinUI.Components.Machines.Models;

namespace AgentsTray.WinUI.Components.Machines.ViewModels;

/// <summary>A step in the Add machine window's header: its number and name, the current one strong, the done ones checked.</summary>
public sealed record AddStepItem(AddMachineStep Step, string Name, bool IsCurrent, bool IsDone)
{
    public string Number => ((int)Step + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public bool IsAhead => !IsCurrent && !IsDone;
}
