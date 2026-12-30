using AgentsToolkit.Domain.Installations;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>
///     Installing an agent that a machine lacks (Settings › Installations, the Add subscription window): the methods to
///     install it with (its own installer first, marked as recommended), the picked one (else the first), and the line
///     under them: the command it runs in a terminal, or why it cannot.
/// </summary>
public static class InstallPicks
{
    /// <param name="methods">The methods the backend offers; null while it has not said.</param>
    /// <param name="choice">The method the person picked; null for none yet.</param>
    /// <param name="plan">A method's plan once the backend made it; null while it is on its way.</param>
    public static InstallPick Pick(IReadOnlyList<InstallMethod>? methods, InstallMethod? choice,
        Func<InstallMethod, SwitchPlan?>? plan, Texts t)
    {
        if (methods is not { Count: > 0 } || plan is null) return InstallPick.None;

        var options = methods
            .Select((method, index) => new InstallOption(method,
                index == 0 ? t.FormatWith(t.InstallRecommended, t.MethodName(method)) : t.MethodName(method)))
            .ToList();
        var picked = choice is { } chosen && methods.Contains(chosen) ? chosen : methods[0];
        return plan(picked) switch
        {
            SwitchPlan.Run run => new InstallPick(options, picked, true, t.FormatWith(t.InstallCommandHelp, run.Display)),
            SwitchPlan.Unsupported blocked => new InstallPick(options, picked, false,
                t.SwitchBlockText(blocked.Reason, blocked.Tool)),
            _ => new InstallPick(options, picked, false, "")
        };
    }
}
