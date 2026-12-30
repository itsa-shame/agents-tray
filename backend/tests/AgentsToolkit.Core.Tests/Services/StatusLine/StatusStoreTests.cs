using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;

namespace AgentsToolkit.Core.Tests.Services.StatusLine;

public class StatusStoreTests
{
    private static StatusRecord Record(string sessionId, DateTimeOffset observedAt, string account = "main")
    {
        return new StatusRecord(sessionId, account, "claude-opus-5-5", 12.5, 1_000_000, 125_000,
            new RateWindow(20, observedAt.AddHours(2)), null, observedAt, @"D:\Projects");
    }

    [Fact]
    public void Writes_and_reads_back_records()
    {
        using var dir = new TempDir();
        var store = new StatusStore(dir.Path);
        var now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
        var record = Record("abc", now);

        store.Write(record);
        store.Write(Record("def", now, "work"));

        var all = store.ReadAll();
        Assert.Equal(2, all.Count);
        Assert.Contains(record, all);
    }

    [Fact]
    public void Overwrites_the_record_of_the_same_session()
    {
        using var dir = new TempDir();
        var store = new StatusStore(dir.Path);
        var now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

        store.Write(Record("abc", now));
        store.Write(Record("abc", now.AddMinutes(1)));

        var only = Assert.Single(store.ReadAll());
        Assert.Equal(now.AddMinutes(1), only.ObservedAt);
    }

    [Fact]
    public void Skips_unreadable_files()
    {
        using var dir = new TempDir();
        dir.Write("broken.json", "{not json");
        dir.Write("other.txt", "ignored");
        var store = new StatusStore(dir.Path);

        Assert.Empty(store.ReadAll());
    }

    [Fact]
    public void A_missing_directory_reads_as_empty()
    {
        var store = new StatusStore(@"Z:\nowhere\status");
        Assert.Empty(store.ReadAll());
    }

    [Fact]
    public void Prunes_old_records()
    {
        using var dir = new TempDir();
        var store = new StatusStore(dir.Path);
        var now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
        store.Write(Record("old", now.AddDays(-20)));
        store.Write(Record("new", now.AddDays(-1)));

        var removed = store.Prune(TimeSpan.FromDays(14), now);

        Assert.Equal(1, removed);
        Assert.Equal("new", Assert.Single(store.ReadAll()).SessionId);
    }

    [Fact]
    public void Refuses_unsafe_session_ids()
    {
        using var dir = new TempDir();
        var store = new StatusStore(dir.Path);
        Assert.Throws<ArgumentException>(() => store.Write(Record("..\\evil", DateTimeOffset.UnixEpoch)));
    }
}