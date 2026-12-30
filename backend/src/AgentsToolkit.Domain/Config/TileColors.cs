namespace AgentsToolkit.Domain.Config;

/// <summary>A subscription tile's background: none, or one of a few soft tints.</summary>
public enum TileColor
{
    None,
    Red,
    Orange,
    Yellow,
    Green,
    Teal,
    Blue,
    Purple,
    Pink,
    Gray
}

/// <summary>The tile backgrounds and their stored codes; how each one looks is <c>TileTints</c>.</summary>
public static class TileColors
{
    public static IReadOnlyList<TileColor> All { get; } = Enum.GetValues<TileColor>();

    public static string Code(TileColor color)
    {
        return color.ToString().ToLowerInvariant();
    }

    public static TileColor? Parse(string? code)
    {
        var wanted = code?.Trim().ToLowerInvariant();
        return All.Where(color => Code(color) == wanted).Select(color => (TileColor?)color).FirstOrDefault();
    }
}
