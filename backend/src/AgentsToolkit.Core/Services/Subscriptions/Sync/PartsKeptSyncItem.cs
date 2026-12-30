using System.Text;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>
///     A file copied whole but for the parts another feature keeps in it (docs/shared-toolkit/PLAN.md, K11): compared
///     and copied without them, written with the target's own, and when the source has no such file, the target keeps
///     only its parts. A file that holds nothing but the parts counts as missing.
/// </summary>
public sealed class PartsKeptSyncItem(SeedItem seed, IFileParts parts) : SyncItem(seed)
{
    public override IReadOnlyList<string> Entries(string home)
    {
        return Text(home) is { } text && parts.Without(text).Trim().Length > 0 ? [""] : [];
    }

    public override byte[] Read(string home, string entry)
    {
        return Encoding.UTF8.GetBytes(parts.Without(Text(home) ?? ""));
    }

    public override bool IsSame(byte[] contents, byte[] other)
    {
        return parts.Same(Encoding.UTF8.GetString(contents), Encoding.UTF8.GetString(other));
    }

    public override void Write(string home, string entry, byte[] contents)
    {
        SharedFile.WriteAllTextAtomic(PathIn(home), parts.With(Encoding.UTF8.GetString(contents), Text(home)));
    }

    public override void Delete(string home, string entry)
    {
        var kept = parts.With("", Text(home));
        if (kept.Trim().Length > 0) SharedFile.WriteAllTextAtomic(PathIn(home), kept);
        else File.Delete(PathIn(home));
    }

    /// <summary>The file's text; null when it is not there, is empty or is a link.</summary>
    private string? Text(string home)
    {
        return new FileInfo(PathIn(home)) is { Exists: true, Length: > 0, LinkTarget: null }
            ? SharedFile.ReadAllText(PathIn(home))
            : null;
    }

    private string PathIn(string home)
    {
        return Path.Combine(home, Seed.RelativePath);
    }
}
