using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>A file copied whole (settings.json, CLAUDE.md, config.toml); an empty one counts as missing.</summary>
public sealed class FileSyncItem(SeedItem seed) : SyncItem(seed)
{
    public override IReadOnlyList<string> Entries(string home)
    {
        return new FileInfo(PathIn(home)) is { Exists: true, Length: > 0, LinkTarget: null } ? [""] : [];
    }

    public override byte[] Read(string home, string entry)
    {
        return File.ReadAllBytes(PathIn(home));
    }

    public override void Write(string home, string entry, byte[] contents)
    {
        SharedFile.WriteAllBytesAtomic(PathIn(home), contents);
    }

    public override void Delete(string home, string entry)
    {
        File.Delete(PathIn(home));
    }

    private string PathIn(string home)
    {
        return Path.Combine(home, Seed.RelativePath);
    }
}
