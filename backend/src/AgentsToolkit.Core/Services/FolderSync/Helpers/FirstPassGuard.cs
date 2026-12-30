namespace AgentsToolkit.Core.Services.FolderSync.Helpers;

/// <summary>
///     When a first pass has taken files from the local folder it copies (a first pass only copies to a new copy, so it
///     never should): fewer than half of the files its first scan counted, 5 at least gone, or none left of some.
/// </summary>
public static class FirstPassGuard
{
    /// <summary>The fewest files gone that count as a loss (unless none is left).</summary>
    public const long MinLost = 5;

    public static bool Lost(long baseline, long now)
    {
        if (baseline <= 0 || now >= baseline) return false;

        return now == 0 || (baseline - now >= MinLost && now * 2 < baseline);
    }
}
