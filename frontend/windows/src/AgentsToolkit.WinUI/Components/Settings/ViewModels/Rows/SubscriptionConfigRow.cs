using System.Windows.Input;
using AgentsToolkit.WinUI.Common.Controls;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A subscription of the agent and the configuration it starts with (a select; its options carry the
///     subscription's id).
/// </summary>
public sealed record SubscriptionConfigRow(
    string Id,
    string Name,
    IReadOnlyList<SelectOption> Options,
    object Selected,
    ICommand Choose)
{
    public bool Equals(SubscriptionConfigRow? other)
    {
        return other is not null && Id == other.Id && Name == other.Name && Equals(Selected, other.Selected) &&
               Options.SequenceEqual(other.Options);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Name, Selected);
    }
}