using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class LaunchMarkerStoreTests
{
    [Fact]
    public void Writes_reads_and_deletes_markers()
    {
        using var dir = new TempDir();
        var store = new LaunchMarkerStore(dir.Path);
        var marker = new LaunchMarker(4242, "work", DateTimeOffset.FromUnixTimeSeconds(1_794_917_000));

        store.Write(marker);
        Assert.Equal(marker, store.Read(4242));

        store.Delete(4242);
        Assert.Null(store.Read(4242));
    }

    [Fact]
    public void Unknown_or_broken_markers_read_as_null()
    {
        using var dir = new TempDir();
        dir.Write("77.json", "garbage");
        var store = new LaunchMarkerStore(dir.Path);

        Assert.Null(store.Read(77));
        Assert.Null(store.Read(78));
        store.Delete(78);
    }

    [Fact]
    public void Removes_markers_of_processes_that_are_gone()
    {
        using var dir = new TempDir();
        var store = new LaunchMarkerStore(dir.Path);
        store.Write(new LaunchMarker(1, "work", DateTimeOffset.UnixEpoch));
        store.Write(new LaunchMarker(2, "work", DateTimeOffset.UnixEpoch));

        var removed = store.RemoveWhere(pid => pid == 1);

        Assert.Equal(1, removed);
        Assert.Null(store.Read(1));
        Assert.NotNull(store.Read(2));
    }
}