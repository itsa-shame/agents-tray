using AgentsToolkit.Sandbox.Services.Mutagen;
using AgentsToolkit.Sandbox.Services.Mutagen.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Mutagen;

/// <summary>The Mutagen stand-in's sessions on a scratch data folder.</summary>
public sealed class MutagenStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-store-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        Directory.Delete(_root, true);
    }

    [Fact]
    public async Task A_session_is_removed_only_after_its_cycle_so_a_copy_deleted_next_reaches_no_folder()
    {
        var store = new MutagenStore(_root);
        store.Save(new SyncSession("site", "sync_1", Path.Combine(_root, "alpha"), "build-box", "/copy"));
        Task removal;
        using (store.Cycling("site"))
        {
            removal = Task.Run(() => store.Remove("site"));
            await Task.Delay(200);
            Assert.False(removal.IsCompleted);
            Assert.NotNull(store.Find("site"));
        }

        await removal.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Null(store.Find("site"));
    }
}
