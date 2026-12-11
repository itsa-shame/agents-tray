using AgentsTray.Backend.Api;
using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Tests.Folders;

public sealed class FoldersApiTests
{
    [Fact]
    public async Task A_desktop_without_folder_mappings_lists_none_and_refuses_changes_and_the_copies_methods()
    {
        var api = new FoldersApi(null);

        Assert.Empty(await api.ListAsync());
        var map = await Assert.ThrowsAsync<BackendException>(() => api.MapAsync("build", "/home/user/site", null));
        var copy = await Assert.ThrowsAsync<BackendException>(() => api.CopyRefsAsync("site-0a1b2c3d"));
        var resolve = await Assert.ThrowsAsync<BackendException>(() =>
            api.ResolveAsync("build", "/home/user/site", new FolderResolution(FolderKeep.Local)));

        Assert.Equal(BackendErrorCode.Unsupported, map.Code);
        Assert.Equal(BackendErrorCode.Unsupported, copy.Code);
        Assert.Equal(BackendErrorCode.InvalidArgument, resolve.Code);
    }

    [Fact]
    public async Task A_server_keeps_no_mappings_of_its_own()
    {
        var api = new ServerFoldersApi(null!);

        Assert.Empty(await api.ListAsync());
        var map = await Assert.ThrowsAsync<BackendException>(() => api.MapAsync("build", "/home/user/site", null));
        Assert.Equal(BackendErrorCode.Unsupported, map.Code);
    }
}
