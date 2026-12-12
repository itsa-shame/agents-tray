using AgentsTray.Domain.Config;
using AgentsTray.WinUI.Common.Platform;
using AgentsTray.WinUI.Common.Shell;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Tests.Common.Shell;

/// <summary>The folders menu: "Choose folder…" carries its id for the test engine and asks for a folder.</summary>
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
}
