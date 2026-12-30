using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Mcp.Models;

/// <summary>A subscription in a token's sheet: ticked when it has the token.</summary>
/// <param name="Note">Which other token it has now and would lose; empty otherwise.</param>
public sealed record TokenSubscriptionRow(string Id, string Text, string Note, bool IsChecked, ICommand Toggle)
{
    public string RowId => "token-subscription:" + Id;
}
