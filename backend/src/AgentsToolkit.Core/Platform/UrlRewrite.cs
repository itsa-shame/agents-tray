namespace AgentsToolkit.Core.Platform;

/// <summary>
///     URL prefixes mapped to others (<c>https://registry.npmjs.org/</c> → <c>http://127.0.0.1:41234/feeds/npm/</c>); the
///     longest matching prefix wins. With <see cref="BlockOthers" /> a URL no prefix matches goes to
///     <see cref="Blocked" />, a local port nothing listens on, so it fails at once and never reaches the internet.
/// </summary>
public sealed record UrlRewrite(IReadOnlyList<UrlPrefix> Prefixes, bool BlockOthers)
{
    public const string Blocked = "http://127.0.0.1:9/blocked/";

    public Uri? Rewrite(Uri uri)
    {
        var text = uri.OriginalString;
        var match = Prefixes
            .Where(prefix => text.StartsWith(prefix.From, StringComparison.OrdinalIgnoreCase))
            .MaxBy(prefix => prefix.From.Length);
        if (match is not null) return new Uri(match.To + text[match.From.Length..]);

        return BlockOthers ? new Uri(Blocked + Uri.EscapeDataString(text)) : null;
    }
}
