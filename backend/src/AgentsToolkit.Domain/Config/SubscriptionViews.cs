namespace AgentsToolkit.Domain.Config;

/// <summary>The stored codes of the subscription view (<see cref="TileMode" />): <c>tiles</c>, <c>icons</c>, <c>list</c>.</summary>
public static class SubscriptionViews
{
    public static string Code(TileMode view)
    {
        return view switch
        {
            TileMode.TwoRows => "icons",
            TileMode.List => "list",
            _ => "tiles"
        };
    }

    /// <summary>Case aside; null for a code it does not know.</summary>
    public static TileMode? Parse(string? code)
    {
        return code?.Trim().ToLowerInvariant() switch
        {
            "tiles" => TileMode.Row,
            "icons" => TileMode.TwoRows,
            "list" => TileMode.List,
            _ => null
        };
    }
}
