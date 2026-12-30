namespace AgentsToolkit.Core.Services.ServerSetup.Failures;

/// <summary>
///     Takes a setup login's password out of every text that leaves a run: the steps' output, the failures' details,
///     ssh's stderr in the log. The scripts never print it (the wrapper feeds it to sudo only); this is the second guard.
/// </summary>
public static class SecretScrubber
{
    public const string Mask = "********";

    /// <summary>A scrubber of <paramref name="secret" />; the text as it is when there is none.</summary>
    public static Func<string, string> For(string? secret)
    {
        if (string.IsNullOrEmpty(secret)) return static text => text;

        return text => text.Contains(secret, StringComparison.Ordinal)
            ? text.Replace(secret, Mask, StringComparison.Ordinal)
            : text;
    }
}
