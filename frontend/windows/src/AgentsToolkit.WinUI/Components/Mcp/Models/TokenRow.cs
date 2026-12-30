using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Mcp.Models;

/// <summary>A row of the tokens table: a click selects it, a double click opens its sheet.</summary>
/// <param name="Rights">What it allows, in a few words.</param>
/// <param name="Subscriptions">The subscriptions that have it, by agent and name.</param>
public sealed record TokenRow(
    string Id,
    string Name,
    string Rights,
    string Subscriptions,
    bool IsSelected,
    ICommand Select,
    ICommand Edit)
{
    /// <summary>The row's id for the test engine: tokens' own ids are made up anew each time.</summary>
    public string RowId => "token:" + Name;
}
