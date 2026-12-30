using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;

namespace AgentsToolkit.Domain.Tests.Config.Draft;

public class FolderChoicesTests
{
    private const string Home = @"C:\Users\user";
    private const string Site = @"D:\Projects\site";
    private const string Shop = @"D:\Projects\shop";
    private const string Importer = @"D:\Projects\importer";

    private static readonly AppConfig Defaults = AppConfig.Defaults(Home);

    [Fact]
    public void The_start_list_begins_with_the_default_folder_without_repeats()
    {
        var config = Defaults with { LastFolder = Site };

        Assert.Equal([Site, Shop], FolderChoices.StartIn(config, [Shop, @"d:\projects\SITE"]));
    }

    [Fact]
    public void A_pinned_folder_comes_first_and_the_last_one_stays_in_the_list()
    {
        var config = Defaults with { PinnedFolder = Shop, LastFolder = Importer };

        Assert.Equal([Shop, Importer, Site], FolderChoices.StartIn(config, [Site, Shop]));
    }

    [Fact]
    public void Hidden_folders_leave_the_lists_but_the_default_and_the_pinned_one_never_do()
    {
        var config = Defaults with
        {
            PinnedFolder = Shop, LastFolder = Importer,
            HiddenFolders = HiddenFolders.None.Hide(Shop).Hide(@"d:\projects\IMPORTER\").Hide(Site)
        };

        Assert.Equal([Shop], FolderChoices.StartIn(config, [Site, Shop]));
        Assert.Equal([Shop], FolderChoices.ToPin(config, [Site]));
        Assert.Equal([Shop, Importer, Site], FolderChoices.Known(config, [Site]));
    }

    [Fact]
    public void Without_any_folder_the_start_list_is_home()
    {
        Assert.Equal([Home], FolderChoices.StartIn(Defaults, []));
    }

    [Fact]
    public void Folders_to_pin_are_the_pinned_the_last_and_the_recent_ones()
    {
        var config = Defaults with { PinnedFolder = Shop, LastFolder = Importer };

        Assert.Equal([Shop, Importer, Site], FolderChoices.ToPin(config, [Site, Shop]));
    }

    [Fact]
    public void Home_is_no_folder_to_pin_unless_it_was_used()
    {
        Assert.Empty(FolderChoices.ToPin(Defaults, []));
        Assert.Equal([Home], FolderChoices.ToPin(Defaults, [Home]));
    }

    [Fact]
    public void Folders_compare_without_case()
    {
        Assert.True(FolderChoices.Same(@"D:\Projects\Site", @"d:\projects\site"));
        Assert.False(FolderChoices.Same(Site, Shop));
        Assert.False(FolderChoices.Same(Site, null));
    }
}