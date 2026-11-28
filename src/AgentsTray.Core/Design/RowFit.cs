namespace AgentsTray.Core.Design;

/// <summary>
/// Widths for items laid side by side in a row of limited width (the card's name rows): every item at its
/// natural width while they fit; otherwise the items that may shrink give up the excess, the last one first,
/// each down to nothing, so a plan text goes before the name in front of it. Items that do not shrink keep
/// their width even when the row stays too wide.
/// </summary>
public static class RowFit
{
    public static IReadOnlyList<double> Widths(IReadOnlyList<double> natural, IReadOnlyList<bool> shrinks, double spacing, double available)
    {
        if (natural.Count != shrinks.Count)
        {
            throw new ArgumentException($"{natural.Count} widths but {shrinks.Count} shrink flags", nameof(shrinks));
        }

        var widths = natural.Select(width => Math.Max(0, width)).ToArray();
        if (widths.Length == 0 || double.IsInfinity(available))
        {
            return widths;
        }

        var excess = widths.Sum() + spacing * (widths.Length - 1) - available;
        for (var i = widths.Length - 1; i >= 0 && excess > 0; i--)
        {
            if (!shrinks[i])
            {
                continue;
            }

            var taken = Math.Min(excess, widths[i]);
            widths[i] -= taken;
            excess -= taken;
        }

        return widths;
    }
}
