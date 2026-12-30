using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.TestEngine.Services.Shell;
using AgentsToolkit.UI.Common.Platform;

namespace AgentsToolkit.TestEngine.Tests.Services.Shell;

public class MenuDataTests
{
    private static readonly List<string> Ran = [];

    private static readonly IReadOnlyList<MenuEntry> Menu =
    [
        new MenuCommand("Settings…", () => Ran.Add("settings"), true),
        new MenuSeparator(),
        new SubMenu("Language", [
            new MenuCommand("English", () => Ran.Add("en"), IsChecked: true),
            new MenuCommand("Русский", () => Ran.Add("ru"))
        ]),
        new MenuCommand("New agent", () => Ran.Add("new"), IsEnabled: false)
    ];

    [Fact]
    public void A_menu_becomes_data_with_its_states()
    {
        var data = MenuData.Of(Menu);

        Assert.Equal(["command", "separator", "submenu", "command"], data.Select(item => item["type"]));
        Assert.Equal(true, data[0]["default"]);
        var language = (IReadOnlyList<Dictionary<string, object?>>)data[2]["items"]!;
        Assert.Equal(true, language[0]["checked"]);
        Assert.Equal(false, data[3]["enabled"]);
    }

    [Fact]
    public void An_entry_is_found_by_its_texts_submenus_first()
    {
        MenuData.Find(Menu, ["Language", "Русский"]).Run();

        Assert.Contains("ru", Ran);
        Assert.Equal("Settings…", MenuData.Find(Menu, ["Settings…"]).Text);
    }

    [Theory]
    [InlineData(new[] { "Exit" }, RpcErrorCodes.NotFound)]
    [InlineData(new[] { "New agent" }, RpcErrorCodes.NotActionable)]
    [InlineData(new[] { "Language" }, RpcErrorCodes.NotActionable)]
    [InlineData(new[] { "Settings…", "More" }, RpcErrorCodes.NotActionable)]
    public void A_missing_greyed_or_misread_entry_is_refused(string[] path, int code)
    {
        Assert.Equal(code, Assert.Throws<EngineException>(() => MenuData.Find(Menu, path)).Code);
    }
}
