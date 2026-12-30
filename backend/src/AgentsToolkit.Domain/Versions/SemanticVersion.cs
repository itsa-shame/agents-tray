using System.Globalization;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Versions;

/// <summary>
///     An agent's version, <c>major.minor.patch</c> with an optional prerelease (<c>0.172.0-alpha.3</c>). Ordered by the
///     numbers, a prerelease before its release; prereleases compare by their text. A <c>v</c> or <c>rust-v</c> prefix
///     (GitHub tags) is allowed when parsing; a fourth number (Windows file versions, <c>2.1.332.0</c>) is dropped by
///     <see cref="Find" />.
/// </summary>
public sealed partial record SemanticVersion(int Major, int Minor, int Patch, string Prerelease)
    : IComparable<SemanticVersion>
{
    public bool IsRelease => Prerelease.Length == 0;

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null) return 1;

        var numbers = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));
        if (numbers != 0) return numbers;

        return (IsRelease, other.IsRelease) switch
        {
            (true, true) => 0,
            (true, false) => 1,
            (false, true) => -1,
            _ => string.CompareOrdinal(Prerelease, other.Prerelease)
        };
    }

    /// <summary>The whole text is one version (with an optional tag prefix), else null.</summary>
    public static SemanticVersion? Parse(string? text)
    {
        return text is not null && Whole().Match(text.Trim()) is { Success: true } match ? From(match) : null;
    }

    /// <summary>The first version inside a tool's output (<c>codex-cli 0.171.0</c>, <c>2.1.332 (Claude Code)</c>), else null.</summary>
    public static SemanticVersion? Find(string? output)
    {
        return output is not null && Inside().Match(output) is { Success: true } match ? From(match) : null;
    }

    public override string ToString()
    {
        return IsRelease ? $"{Major}.{Minor}.{Patch}" : $"{Major}.{Minor}.{Patch}-{Prerelease}";
    }

    private static SemanticVersion? From(Match match)
    {
        if (!int.TryParse(match.Groups["major"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var major)
            || !int.TryParse(match.Groups["minor"].Value, NumberStyles.None, CultureInfo.InvariantCulture,
                out var minor)
            || !int.TryParse(match.Groups["patch"].Value, NumberStyles.None, CultureInfo.InvariantCulture,
                out var patch))
            return null;

        return new SemanticVersion(major, minor, patch, match.Groups["pre"].Value);
    }

    [GeneratedRegex(
        @"^(?:rust-)?v?(?<major>\d{1,6})\.(?<minor>\d{1,6})\.(?<patch>\d{1,6})(?:-(?<pre>[0-9A-Za-z]+(?:\.[0-9A-Za-z]+)*))?$")]
    private static partial Regex Whole();

    [GeneratedRegex(
        @"(?<![\d.])(?<major>\d{1,6})\.(?<minor>\d{1,6})\.(?<patch>\d{1,6})(?:-(?<pre>[0-9A-Za-z]+(?:\.[0-9A-Za-z]+)*))?")]
    private static partial Regex Inside();
}