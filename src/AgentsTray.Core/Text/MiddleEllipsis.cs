namespace AgentsTray.Core.Text;

/// <summary>
/// Shortens a text with "…" in its middle, keeping a third of what fits from its start and two thirds from its end, where
/// a path names its folder. WinUI has no middle ellipsis (a label set to middle truncation ends in "…"), so the Windows
/// head fits labels with <see cref="Fit"/>; the other systems draw it themselves.
/// </summary>
public static class MiddleEllipsis
{
    public const string Ellipsis = "…";

    /// <summary><paramref name="text"/> with at most <paramref name="keep"/> of its characters and "…" between them.</summary>
    public static string Shorten(string text, int keep)
    {
        if (keep >= text.Length)
        {
            return text;
        }

        if (keep <= 0)
        {
            return Ellipsis;
        }

        var head = keep / 3;
        var tail = keep - head;
        return string.Concat(text.AsSpan(0, head), Ellipsis, text.AsSpan(text.Length - tail));
    }

    /// <summary>
    /// The longest <see cref="Shorten"/> of <paramref name="text"/> whose <paramref name="measure"/> fits in
    /// <paramref name="width"/>; the text itself when it fits, "…" when nothing does. A binary search over the number of
    /// characters kept: the measure grows with it.
    /// </summary>
    public static string Fit(string text, double width, Func<string, double> measure)
    {
        if (measure(text) <= width)
        {
            return text;
        }

        var (low, high) = (0, text.Length - 1);
        while (low < high)
        {
            var mid = (low + high + 1) / 2;
            if (measure(Shorten(text, mid)) <= width)
            {
                low = mid;
            }
            else
            {
                high = mid - 1;
            }
        }

        return Shorten(text, low);
    }
}
