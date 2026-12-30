using System.Globalization;
using System.Windows.Input;

namespace AgentsToolkit.WinUI.Common.Sheets;

/// <summary>
///     A step in a sheet's path (docs/settings-sheets/PLAN.md): its place and name, the current one strong, those behind
///     ticked. A sheet whose steps can be visited in any order gives each a command that goes there.
/// </summary>
/// <param name="Key">The step's name in code: <c>sheet-step:Choose</c> (docs/testing/harness/ui-ids.md).</param>
/// <param name="Go">Goes to the step; null where the path is walked with Back and Next only.</param>
public sealed record SheetStep(string Key, int Position, string Name, bool IsCurrent, bool IsDone, ICommand? Go)
{
    public string Number => Position.ToString(CultureInfo.InvariantCulture);

    public bool IsAhead => !IsCurrent && !IsDone;

    public string Id => "sheet-step:" + Key;
}
