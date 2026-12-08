using System.Windows.Input;
using AgentsTray.WinUI.Common.Controls;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A subscription and the launch method it starts in (a select: the default, named, or one of the apps; its options
///     carry the subscription's key).
/// </summary>
/// <param name="Key">The agent's code and the subscription's id (<c>claude:work</c>): the row's AutomationId key.</param>
public sealed record SubscriptionMethodRow(
    string Key,
    string Name,
    IReadOnlyList<SelectOption> Options,
    object Selected,
    ICommand Choose)
{
    public bool Equals(SubscriptionMethodRow? other)
    {
        return other is not null && Key == other.Key && Name == other.Name && Equals(Selected, other.Selected) &&
               Options.SequenceEqual(other.Options);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Key, Name, Selected);
    }
}
