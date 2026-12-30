using AgentsToolkit.UI.Common;

namespace AgentsToolkit.UI.Components.Card.Models;

/// <summary>
///     A model pool's windows (its name null when the agent has one pool) and its cell in the details' two-column
///     grid.
/// </summary>
public sealed record LimitGroup(string? Name, ValueList<LimitRow> Rows)
{
    public int Column { get; init; }

    public int GridRow { get; init; }
}