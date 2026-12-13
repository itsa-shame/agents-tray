using AgentsTray.Backend.Folders;
using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Tests.Folders;

public sealed class FoldersApiTests
{
    [Fact]
    public async Task A_desktop_without_folder_mappings_lists_none_and_refuses_changes()
    {
        var api = new FoldersApi(null);

        Assert.Empty(await api.ListAsync());
        var map = await Assert.ThrowsAsync<BackendException>(() => api.MapAsync("build", "/home/user/site", null));
        var resolve = await Assert.ThrowsAsync<BackendException>(() =>
            api.ResolveAsync("build", "/home/user/site", new FolderResolution(FolderKeep.Local)));

        Assert.Equal(BackendErrorCode.Unsupported, map.Code);
        Assert.Equal(BackendErrorCode.InvalidArgument, resolve.Code);
    }
}
