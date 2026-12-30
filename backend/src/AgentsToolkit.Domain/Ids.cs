using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain;

/// <summary>Identifiers that end up in file names and command lines, so they are checked strictly.</summary>
public static partial class Ids
{
    private const int MaxAccountSlugLength = 30;

    public static bool IsSessionId(string? value)
    {
        return value is not null && SessionIdPattern().IsMatch(value);
    }

    public static bool IsAccountId(string? value)
    {
        return value is not null && AccountIdPattern().IsMatch(value);
    }

    /// <summary>
    ///     A subscription id made from its name (lower-case letters, digits and dashes; "account" when nothing is left),
    ///     with "-2", "-3"… when it is among <paramref name="takenIds" />.
    /// </summary>
    public static string AccountIdFor(string name, IEnumerable<string> takenIds)
    {
        return UniqueSlug(name, "account", MaxAccountSlugLength, takenIds);
    }

    /// <summary>
    ///     A slug of <paramref name="name" /> (lower-case letters, digits and dashes, at most
    ///     <paramref name="maxLength" />; <paramref name="fallback" /> when nothing is left), with "-2", "-3"… when it is
    ///     among <paramref name="takenIds" />.
    /// </summary>
    internal static string UniqueSlug(string name, string fallback, int maxLength, IEnumerable<string> takenIds)
    {
        var slug = NotSlugChars().Replace(name.ToLowerInvariant(), "-").Trim('-');
        slug = slug.Length > maxLength ? slug[..maxLength].Trim('-') : slug;
        slug = slug.Length == 0 ? fallback : slug;
        var taken = takenIds.ToHashSet(StringComparer.Ordinal);
        if (!taken.Contains(slug)) return slug;

        return Enumerable.Range(2, int.MaxValue - 2).Select(n => $"{slug}-{n}")
            .First(candidate => !taken.Contains(candidate));
    }

    [GeneratedRegex(@"\A[A-Za-z0-9-]{1,64}\z")]
    private static partial Regex SessionIdPattern();

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,39}\z")]
    private static partial Regex AccountIdPattern();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlugChars();
}