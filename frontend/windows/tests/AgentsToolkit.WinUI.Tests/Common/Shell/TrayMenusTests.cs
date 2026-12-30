using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Common.Shell;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Common.Shell;

/// <summary>The menus: "Choose folder…" carries its id for the test engine; "Add subscription" offers every agent.</summary>
public class TrayMenusTests
{
    [Fact]
    public void Choose_folder_carries_its_id_and_asks_for_a_folder()
    {
        var chosen = 0;
        var actions = new FolderMenuActions(_ => { }, () => chosen++, _ => { }, () => { });

        var menu = TrayMenus.Folders(AppConfig.Defaults(@"C:\Users\user"), [@"D:\Projects\site"], Texts.For(Language.En),
            actions);
        var choose = menu.OfType<MenuCommand>().Single(command => command.Id == TrayMenus.ChooseFolderId);
        choose.Run();

        Assert.Equal("choose-folder", TrayMenus.ChooseFolderId);
        Assert.Equal(Texts.For(Language.En).ChooseFolder, choose.Text);
        Assert.Equal(1, chosen);
    }

    [Fact]
    public void The_card_s_folder_menu_lists_the_shown_folders_each_but_the_default_hidden_in_place()
    {
        var started = new List<string>();
        var hidden = new List<string>();
        var config = AppConfig.Defaults(@"C:\Users\user") with
        {
            LastFolder = @"D:\Projects\site", HiddenFolders = HiddenFolders.None.Hide(@"D:\Projects\old")
        };

        var menu = TrayMenus.FolderMenu(config, [@"D:\Projects\old", @"D:\Projects\shop"], Texts.For(Language.En),
            new FolderMenuActions(started.Add, () => { }, _ => { }, () => { }), hidden.Add);
        foreach (var row in menu.Folders) row.Start();
        menu.Folders[1].Hide!();

        Assert.Equal([@"D:\Projects\site", @"D:\Projects\shop"], menu.Folders.Select(row => row.Folder));
        Assert.True(menu.Folders[0].IsDefault);
        Assert.Null(menu.Folders[0].Hide);
        Assert.Equal([@"D:\Projects\site", @"D:\Projects\shop"], started);
        Assert.Equal([@"D:\Projects\shop"], hidden);
        Assert.Contains(menu.Rest, entry => entry is MenuCommand { Id: TrayMenus.ChooseFolderId });
        Assert.Equal("Search folders", menu.SearchPlaceholder);
    }

    [Fact]
    public void A_tile_with_a_browser_profile_offers_to_open_it_and_one_without_does_not()
    {
        var opened = 0;
        var texts = Texts.For(Language.En);

        var with = TrayMenus.Tile(texts, TileLook.Default, () => { }, _ => { }, () => { }, [], null, () => opened++);
        var without = TrayMenus.Tile(texts, TileLook.Default, () => { }, _ => { }, () => { }, [], null);
        with.OfType<MenuCommand>().Single(command => command.Text == texts.OpenBrowser).Run();

        Assert.Equal(1, opened);
        Assert.DoesNotContain(without.OfType<MenuCommand>(), command => command.Text == texts.OpenBrowser);
    }

    [Fact]
    public void Add_subscription_offers_every_agent_installed_or_not_each_opening_the_window_for_it()
    {
        var opened = new List<AgentKind>();

        var menu = TrayMenus.AddSubscription(opened.Add).OfType<MenuCommand>().ToList();
        foreach (var command in menu) command.Run();

        Assert.Equal(["claude", "codex", "antigravity"], menu.Select(command => command.Id));
        Assert.Equal(["Claude…", "Codex…", "Antigravity…"], menu.Select(command => command.Text));
        Assert.Equal([AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity], opened);
    }
}
