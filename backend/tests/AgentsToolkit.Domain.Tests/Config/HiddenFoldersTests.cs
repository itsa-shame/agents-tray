using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Domain.Tests.Config;

public class HiddenFoldersTests
{
    private const string Site = @"D:\Projects\site";
    private const string Shop = @"D:\Projects\shop";

    [Fact]
    public void A_folder_is_hidden_once_without_its_trailing_separator_and_case_aside()
    {
        var hidden = HiddenFolders.None.Hide(Site + @"\").Hide(@"d:\projects\SITE");

        Assert.Equal([Site], hidden.Folders);
        Assert.True(hidden.Contains(@"d:\projects\site\"));
        Assert.False(hidden.Contains(Shop));
    }

    [Fact]
    public void Showing_a_folder_takes_only_it_out()
    {
        var hidden = new HiddenFolders([Site, Shop]);

        Assert.Equal([Shop], hidden.Show(@"d:\projects\SITE").Folders);
        Assert.Same(hidden, hidden.Show(@"D:\Projects\other"));
        Assert.True(HiddenFolders.None.Show(Site).IsEmpty);
    }

    [Fact]
    public void Two_sets_of_the_same_folders_are_equal_in_any_order()
    {
        Assert.Equal(new HiddenFolders([Site, Shop]), new HiddenFolders([Shop.ToUpperInvariant(), Site]));
        Assert.NotEqual(new HiddenFolders([Site]), new HiddenFolders([Site, Shop]));
        Assert.True(new HiddenFolders([Site]) == HiddenFolders.None.Hide(Site));
    }
}
