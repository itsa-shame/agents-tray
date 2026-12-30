using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Tests.Config.Machines;

public sealed class ServerFoldersTests
{
    [Fact]
    public void A_copy_is_named_by_the_folder_s_own_name_and_an_id_of_its_path()
    {
        var name = ServerFolders.NameFor(@"D:\Projects\My Site", true);

        Assert.Matches(@"^my-site-[0-9a-f]{8}$", name);
        Assert.True(ServerFolders.IsName(name));
    }

    [Fact]
    public void The_same_folder_always_gets_the_same_copy_and_two_of_one_name_get_two()
    {
        Assert.Equal(ServerFolders.NameFor("/home/user/site", false), ServerFolders.NameFor("/home/user/site/", false));
        Assert.NotEqual(ServerFolders.NameFor("/home/user/a/site", false), ServerFolders.NameFor("/home/user/b/site", false));
    }

    [Fact]
    public void Case_counts_only_where_the_file_system_tells_it_apart()
    {
        Assert.Equal(ServerFolders.NameFor(@"D:\Projects\Site", true), ServerFolders.NameFor(@"d:\projects\site", true));
        Assert.NotEqual(ServerFolders.NameFor("/home/user/Site", false), ServerFolders.NameFor("/home/user/site", false));
    }

    [Fact]
    public void A_name_with_nothing_left_of_it_is_a_folder()
    {
        Assert.StartsWith("folder-", ServerFolders.NameFor("/home/user/Проект", false), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("site-0a1b2c3d", true)]
    [InlineData("site", false)]
    [InlineData("../site-0a1b2c3d", false)]
    [InlineData("Site-0a1b2c3d", false)]
    [InlineData("site-0A1B2C3D", false)]
    [InlineData(null, false)]
    public void Only_such_names_are_copies(string? name, bool valid)
    {
        Assert.Equal(valid, ServerFolders.IsName(name));
    }

    [Fact]
    public void A_new_mapping_s_copy_is_named_after_its_folder_with_a_random_id_each_time()
    {
        var first = ServerFolders.NewName(@"D:\Projects\My Site\");
        var second = ServerFolders.NewName(@"D:\Projects\My Site");

        Assert.True(ServerFolders.IsName(first));
        Assert.StartsWith("my-site-", first, StringComparison.Ordinal);
        Assert.NotEqual(first, second);
        Assert.StartsWith("folder-", ServerFolders.NewName("/home/user/Проект"), StringComparison.Ordinal);
    }
}
