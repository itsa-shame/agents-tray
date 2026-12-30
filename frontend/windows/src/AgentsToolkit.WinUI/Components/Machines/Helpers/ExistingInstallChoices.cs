using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.Helpers;

/// <summary>
///     Decision 20 of docs/remote-agents/PLAN.md: what Add machine offers for a server part that is there already. This
///     install's part of an older build is updated in place (a setup through the session); this install's of this build,
///     or one a setup or clean left half-way, is set up again; another install's, a broken one and a newer build than
///     this tray are cleaned first. Clean is always offered.
/// </summary>
public static class ExistingInstallChoices
{
    public static ExistingAction SetUpAction(ExistingInstallKind kind)
    {
        return kind switch
        {
            ExistingInstallKind.Older => ExistingAction.UpdateInPlace,
            ExistingInstallKind.Current or ExistingInstallKind.Incomplete => ExistingAction.SetUpAgain,
            _ => ExistingAction.CleanOnly
        };
    }

    /// <summary>Whether the probe leaves a choice to the user (a part there), or only a refusal or a clear way on.</summary>
    public static bool AsksForChoice(MachineProbe probe)
    {
        return probe.Existing is not null && probe.Session is not null;
    }
}
