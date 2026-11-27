using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests.Config;

public class AppConfigStoreTests
{
    private static readonly AppConfig Defaults = new(Language.En, @"D:\Projects", TerminalTarget.NewWindow);

    [Fact]
    public void A_missing_file_gives_the_defaults()
    {
        using var dir = new TempDir();
        Assert.Equal(Defaults, new AppConfigStore(dir.Combine("config.json")).Load(Defaults));
    }

    [Fact]
    public void Saves_and_loads()
    {
        using var dir = new TempDir();
        var store = new AppConfigStore(dir.Combine("config.json"));
        var config = new AppConfig(Language.Ru, @"D:\Projects", TerminalTarget.NewTab,
            PinnedFolder: dir.Path, LastFolder: Directory.CreateDirectory(dir.Combine("site")).FullName);

        store.Save(config);

        Assert.Equal(config, store.Load(Defaults));
    }

    [Fact]
    public void The_subscription_view_is_saved_only_when_chosen_and_the_old_list_flag_reads_as_the_list()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        var store = new AppConfigStore(path);

        store.Save(Defaults with { SubscriptionView = TileMode.TwoRows });
        Assert.Equal(TileMode.TwoRows, store.Load(Defaults).SubscriptionView);
        Assert.Contains("\"subscriptionView\": \"icons\"", File.ReadAllText(path));

        store.Save(Defaults);
        Assert.Null(store.Load(Defaults).SubscriptionView);
        Assert.DoesNotContain("subscriptionView", File.ReadAllText(path));

        File.WriteAllText(path, """{"subscriptionList": true}""");
        Assert.Equal(TileMode.List, store.Load(Defaults).SubscriptionView);
        File.WriteAllText(path, """{"subscriptionView": "tiles", "subscriptionList": true}""");
        Assert.Equal(TileMode.Row, store.Load(Defaults).SubscriptionView);
    }

    [Fact]
    public void The_pinned_folder_is_saved_as_default_folder_and_left_out_when_not_pinned()
    {
        using var dir = new TempDir();
        var store = new AppConfigStore(dir.Combine("config.json"));

        store.Save(Defaults with { PinnedFolder = dir.Path });
        Assert.Contains("\"defaultFolder\"", File.ReadAllText(dir.Combine("config.json")));

        store.Save(Defaults with { LastFolder = dir.Path });
        var text = File.ReadAllText(dir.Combine("config.json"));
        Assert.DoesNotContain("defaultFolder", text);
        Assert.Contains("\"lastFolder\"", text);
        Assert.Null(store.Load(Defaults).PinnedFolder);
    }

    [Fact]
    public void A_default_folder_set_by_hand_counts_as_pinned()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", $$"""{"defaultFolder":"{{Json(dir.Path)}}"}""");

        var config = new AppConfigStore(path).Load(Defaults);

        Assert.Equal(dir.Path, config.PinnedFolder);
        Assert.Equal(dir.Path, config.DefaultFolder);
    }

    [Fact]
    public void A_last_folder_that_is_gone_is_forgotten()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", $$"""{"lastFolder":"{{Json(dir.Combine("deleted"))}}"}""");

        var config = new AppConfigStore(path).Load(Defaults);

        Assert.Null(config.LastFolder);
        Assert.Equal(Defaults.Home, config.DefaultFolder);
    }

    [Fact]
    public void Bad_values_fall_back_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", """{"language":"ru","defaultFolder":"relative","lastFolder":"also/relative","terminal":"teletype"}""");

        var config = new AppConfigStore(path).Load(Defaults);

        Assert.Equal(Language.Ru, config.Language);
        Assert.Null(config.PinnedFolder);
        Assert.Null(config.LastFolder);
        Assert.Equal(Defaults.Home, config.DefaultFolder);
        Assert.Equal(TerminalTarget.NewWindow, config.Terminal);
    }

    [Fact]
    public void The_linux_terminal_is_kept_when_set_and_left_out_when_not()
    {
        using var dir = new TempDir();
        var store = new AppConfigStore(dir.Combine("config.json"));

        store.Save(Defaults with { PinnedFolder = dir.Path, TerminalApp = "foot" });
        Assert.Equal("foot", store.Load(Defaults).TerminalApp);

        store.Save(Defaults with { PinnedFolder = dir.Path });
        Assert.DoesNotContain("terminalApp", File.ReadAllText(dir.Combine("config.json")));

        var path = dir.Write("config.json", $$"""{"terminalApp":"  ","defaultFolder":"{{Json(dir.Path)}}"}""");
        Assert.Null(new AppConfigStore(path).Load(Defaults).TerminalApp);
    }

    [Fact]
    public void Hotkeys_are_saved_and_loaded_and_left_out_when_none()
    {
        using var dir = new TempDir();
        var store = new AppConfigStore(dir.Combine("config.json"));
        var hotkeys = Hotkeys.None
            .With(HotkeyAction.ToggleCard, Hotkey.Parse("Ctrl+Alt+A"))
            .With(HotkeyAction.History, Hotkey.Parse("Win+Shift+H"));

        store.Save(Defaults with { Hotkeys = hotkeys });
        Assert.Contains("\"toggleCard\": \"Ctrl+Alt+A\"", File.ReadAllText(dir.Combine("config.json")));
        Assert.Equal(hotkeys, store.Load(Defaults).Hotkeys);

        store.Save(Defaults);
        Assert.DoesNotContain("hotkeys", File.ReadAllText(dir.Combine("config.json")));
    }

    [Fact]
    public void Bad_and_repeated_hotkeys_are_dropped()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", """{"hotkeys":{"toggleCard":"Ctrl+Alt+A","newAgent":"Shift+N","history":"ctrl+alt+a"}}""");

        var hotkeys = new AppConfigStore(path).Load(Defaults).Hotkeys;

        Assert.Equal("Ctrl+Alt+A", hotkeys.ToggleCard?.Text);
        Assert.Null(hotkeys.NewAgent);
        Assert.Null(hotkeys.History);
    }

    [Fact]
    public void A_broken_file_gives_the_defaults()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", "][");
        Assert.Equal(Defaults, new AppConfigStore(path).Load(Defaults));
    }

    private static string Json(string path) => path.Replace("\\", "\\\\", StringComparison.Ordinal);
}
