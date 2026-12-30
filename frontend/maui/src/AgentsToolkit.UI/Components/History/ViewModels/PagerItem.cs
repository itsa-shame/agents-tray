using System.Windows.Input;

namespace AgentsToolkit.UI.Components.History.ViewModels;

/// <summary>A page number under the history's results (or a gap, "…"); the current one in the accent.</summary>
public sealed record PagerItem(int Page, string Label, bool IsCurrent, bool IsGap, ICommand Go)
{
    public bool IsPage => !IsGap;
}