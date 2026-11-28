using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests.Config;

public class SettingsDraftTests
{
    private static readonly AppConfig Saved = new(Language.En, @"C:\Users\user", TerminalTarget.NewWindow, PinnedFolder: @"D:\Projects\site");
    private static readonly Hotkeys Keys = Hotkeys.None.With(HotkeyAction.ToggleCard, Hotkey.Parse("Win+Alt+A"));

    [Fact]
    public void A_fresh_draft_changes_nothing()
    {
        Assert.True(SettingsDraft.None.IsEmpty);
        Assert.Equal(Saved, SettingsDraft.None.ApplyTo(Saved));
    }

    [Fact]
    public void A_change_back_to_the_saved_value_is_no_change()
    {
        var draft = new SettingsDraft(
            Language.En, new DefaultChoice("main", AgentKind.Claude), new FolderPin(@"D:\Projects\site"), TerminalTarget.NewWindow, Hotkeys.None);

        Assert.True(draft.Against(Saved, savedDefault: "main").IsEmpty);
    }

    [Fact]
    public void Real_changes_stay()
    {
        var draft = new SettingsDraft(Language.Ru, new DefaultChoice("codex", AgentKind.Codex), Terminal: TerminalTarget.NewTab, Hotkeys: Keys);

        Assert.Equal(draft, draft.Against(Saved, savedDefault: "main"));
        Assert.False(draft.IsEmpty);
    }

    [Fact]
    public void Unpinning_the_folder_is_a_change_of_its_own()
    {
        var lastUsed = new SettingsDraft(Folder: new FolderPin(null));

        Assert.Equal(lastUsed, lastUsed.Against(Saved, savedDefault: "main"));
        Assert.Null(lastUsed.ApplyTo(Saved).PinnedFolder);
        Assert.Equal(@"D:\Projects\site", SettingsDraft.None.ApplyTo(Saved).PinnedFolder);
    }

    [Fact]
    public void The_view_by_number_is_a_choice_of_its_own()
    {
        var saved = Saved with { SubscriptionView = TileMode.TwoRows };
        var byNumber = new SettingsDraft(View: new ViewChoice(null));

        Assert.Equal(byNumber, byNumber.Against(saved, savedDefault: "main"));
        Assert.Null(byNumber.ApplyTo(saved).SubscriptionView);
        Assert.True(new SettingsDraft(View: new ViewChoice(TileMode.TwoRows)).Against(saved, savedDefault: "main").IsEmpty);
        Assert.Equal(TileMode.List, new SettingsDraft(View: new ViewChoice(TileMode.List)).ApplyTo(saved).SubscriptionView);
    }

    [Fact]
    public void Tile_looks_equal_to_the_saved_ones_leave_the_draft()
    {
        var saved = Saved with { Tiles = TileLooks.None.With("work", new TileLook(Hidden: true)) };
        var draft = new SettingsDraft(Tiles: TileLooks.None
            .With("work", new TileLook(Hidden: true))
            .With("main", TileLook.Default)
            .With("codex", new TileLook(Color: TileColor.Green)));

        var left = draft.Against(saved, savedDefault: "main");

        Assert.Equal(TileLooks.None.With("codex", new TileLook(Color: TileColor.Green)), left.Tiles);
        Assert.True(new SettingsDraft(Tiles: TileLooks.None.With("main", TileLook.Default)).Against(saved, savedDefault: "main").IsEmpty);
    }

    [Fact]
    public void Showing_a_hidden_tile_again_is_saved_over_the_saved_looks()
    {
        var saved = Saved with { Tiles = TileLooks.None.With("work", new TileLook(Hidden: true)).With("main", new TileLook(Color: TileColor.Red)) };
        var draft = new SettingsDraft(Tiles: TileLooks.None.With("work", TileLook.Default)).Against(saved, savedDefault: "main");

        var config = draft.ApplyTo(saved);

        Assert.False(draft.IsEmpty);
        Assert.Equal(TileLooks.None.With("main", new TileLook(Color: TileColor.Red)), config.Tiles);
    }

    [Fact]
    public void History_folders_equal_to_the_saved_ones_are_no_change()
    {
        var saved = Saved with { History = HistoryFolders.None.Pin(@"D:\Projects\site") };
        var same = new SettingsDraft(History: HistoryFolders.None.Pin(@"d:\projects\site\"));
        var hidden = new SettingsDraft(History: HistoryFolders.None.Hide(@"D:\Temp"));

        Assert.True(same.Against(saved, savedDefault: "main").IsEmpty);
        Assert.Equal(hidden, hidden.Against(saved, savedDefault: "main"));
        Assert.Equal(HistoryFolders.None.Hide(@"D:\Temp"), hidden.ApplyTo(saved).History);
    }

    [Fact]
    public void Saving_puts_every_change_into_the_config_at_once()
    {
        var draft = new SettingsDraft(Language.Ru, new DefaultChoice("antigravity", AgentKind.Antigravity), new FolderPin(@"D:\Projects\other"),
            TerminalTarget.NewTab, Keys);

        var config = draft.ApplyTo(Saved);

        Assert.Equal(Language.Ru, config.Language);
        Assert.Equal(AgentKind.Antigravity, config.DefaultAgent);
        Assert.Equal(@"D:\Projects\other", config.PinnedFolder);
        Assert.Equal(TerminalTarget.NewTab, config.Terminal);
        Assert.Equal(Keys, config.Hotkeys);
        Assert.Equal(Saved.Home, config.Home);
    }
}
