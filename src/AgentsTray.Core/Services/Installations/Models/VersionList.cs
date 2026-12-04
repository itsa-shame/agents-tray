namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>The versions an agent can be switched to, newest first, with its channels where it has them.</summary>
public sealed record VersionList(IReadOnlyList<string> Versions, string? Latest, string? Stable)
{
    public static readonly VersionList Empty = new([], null, null);

    public bool Equals(VersionList? other)
    {
        return other is not null && Versions.SequenceEqual(other.Versions) && Latest == other.Latest &&
               Stable == other.Stable;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Versions.Count, Latest, Stable);
    }
}