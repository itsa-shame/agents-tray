using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Launch.Telemetry;

namespace AgentsToolkit.Domain.Tests.Config.Draft;

public class SettingsDraftTests
{
    private static readonly AppConfig Saved = new(Language.En, @"C:\Users\user", TerminalTarget.NewWindow,
        PinnedFolder: @"D:\Projects\site");

    private static readonly Hotkeys Keys = Hotkeys.None.With(HotkeyAction.ToggleCard, Hotkey.Parse("Win+Alt+A"));

    [Fact]
    public void A_fresh_draft_changes_nothing()
    {
        Assert.True(SettingsDraft.None.IsEmpty);
        Assert.Equal(Saved, SettingsDraft.None.ApplyTo(Saved));
    }

    [Fact]
    public void The_terminal_emulator_is_drafted_as_typed_and_empty_means_automatic()
    {
        var saved = Saved with { TerminalApp = "foot" };

        Assert.Equal("kitty",
            new SettingsDraft(TerminalApp: TerminalAppChoice.From("  kitty ")).ApplyTo(saved).TerminalApp);
        Assert.Null(new SettingsDraft(TerminalApp: TerminalAppChoice.From("   ")).ApplyTo(saved).TerminalApp);
        Assert.True(new SettingsDraft(TerminalApp: TerminalAppChoice.From("foot")).Against(saved, "main").IsEmpty);
        Assert.Equal(TerminalAppChoice.MaxLength, TerminalAppChoice.From(new string('x', 300)).App!.Length);
    }

    [Fact]
    public void The_stop_action_is_drafted_and_saved_and_its_saved_value_is_no_change()
    {
        var draft = new SettingsDraft(Stop: StopAction.CloseWindow);

        Assert.Equal(draft, draft.Against(Saved, "main"));
        Assert.Equal(StopAction.CloseWindow, draft.ApplyTo(Saved).StopAction);
        Assert.True(new SettingsDraft(Stop: StopAction.CloseTab).Against(Saved, "main").IsEmpty);
    }

    [Fact]
    public void A_change_back_to_the_saved_value_is_no_change()
    {
        var draft = new SettingsDraft(
            Language.En, new DefaultChoice("main", AgentKind.Claude), new FolderPin(@"D:\Projects\site"),
            TerminalTarget.NewWindow, Hotkeys.None);

        Assert.True(draft.Against(Saved, "main").IsEmpty);
    }

    [Fact]
    public void Real_changes_stay()
    {
        var draft = new SettingsDraft(Language.Ru, new DefaultChoice("codex", AgentKind.Codex),
            Terminal: TerminalTarget.NewTab, Hotkeys: Keys);

        Assert.Equal(draft, draft.Against(Saved, "main"));
        Assert.False(draft.IsEmpty);
    }

    [Fact]
    public void Unpinning_the_folder_is_a_change_of_its_own()
    {
        var lastUsed = new SettingsDraft(Folder: new FolderPin(null));

        Assert.Equal(lastUsed, lastUsed.Against(Saved, "main"));
        Assert.Null(lastUsed.ApplyTo(Saved).PinnedFolder);
        Assert.Equal(@"D:\Projects\site", SettingsDraft.None.ApplyTo(Saved).PinnedFolder);
    }

    [Fact]
    public void The_view_by_number_is_a_choice_of_its_own()
    {
        var saved = Saved with { SubscriptionView = TileMode.TwoRows };
        var byNumber = new SettingsDraft(View: new ViewChoice(null));

        Assert.Equal(byNumber, byNumber.Against(saved, "main"));
        Assert.Null(byNumber.ApplyTo(saved).SubscriptionView);
        Assert.True(new SettingsDraft(View: new ViewChoice(TileMode.TwoRows)).Against(saved, "main").IsEmpty);
        Assert.Equal(TileMode.List,
            new SettingsDraft(View: new ViewChoice(TileMode.List)).ApplyTo(saved).SubscriptionView);
    }

    [Fact]
    public void Tile_looks_equal_to_the_saved_ones_leave_the_draft()
    {
        var saved = Saved with { Tiles = TileLooks.None.With("work", new TileLook(true)) };
        var draft = new SettingsDraft(Tiles: TileLooks.None
            .With("work", new TileLook(true))
            .With("main", TileLook.Default)
            .With("codex", new TileLook(Color: TileColor.Green)));

        var left = draft.Against(saved, "main");

        Assert.Equal(TileLooks.None.With("codex", new TileLook(Color: TileColor.Green)), left.Tiles);
        Assert.True(new SettingsDraft(Tiles: TileLooks.None.With("main", TileLook.Default)).Against(saved, "main")
            .IsEmpty);
    }

    [Fact]
    public void Showing_a_hidden_tile_again_is_saved_over_the_saved_looks()
    {
        var saved = Saved with
        {
            Tiles = TileLooks.None.With("work", new TileLook(true)).With("main", new TileLook(Color: TileColor.Red))
        };
        var draft = new SettingsDraft(Tiles: TileLooks.None.With("work", TileLook.Default)).Against(saved, "main");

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

        Assert.True(same.Against(saved, "main").IsEmpty);
        Assert.Equal(hidden, hidden.Against(saved, "main"));
        Assert.Equal(HistoryFolders.None.Hide(@"D:\Temp"), hidden.ApplyTo(saved).History);
    }

    [Fact]
    public void Hidden_folders_equal_to_the_saved_ones_are_no_change()
    {
        var saved = Saved with { HiddenFolders = HiddenFolders.None.Hide(@"D:\Downloads") };
        var same = new SettingsDraft(Hidden: HiddenFolders.None.Hide(@"d:\downloads\"));
        var more = new SettingsDraft(Hidden: HiddenFolders.None.Hide(@"D:\Downloads").Hide(@"D:\Temp"));

        Assert.True(same.Against(saved, "main").IsEmpty);
        Assert.Equal(more, more.Against(saved, "main"));
        Assert.Equal(more.Hidden, more.ApplyTo(saved).HiddenFolders);
    }

    [Fact]
    public void Telemetry_choices_equal_to_the_saved_ones_are_no_change()
    {
        var saved = Saved with { Telemetry = TelemetryChoices.None.With(TelemetrySwitches.CodexAnalytics, false) };
        var same = new SettingsDraft(Telemetry: new TelemetryChoices(["codex-analytics"]));
        var allOff = new SettingsDraft(Telemetry: TelemetryChoices.None);

        Assert.True(same.Against(saved, "main").IsEmpty);
        Assert.Equal(allOff, allOff.Against(saved, "main"));
        Assert.Equal(TelemetryChoices.None, allOff.ApplyTo(saved).Telemetry);
    }

    [Fact]
    public void Saving_puts_every_change_into_the_config_at_once()
    {
        var draft = new SettingsDraft(Language.Ru, new DefaultChoice("antigravity", AgentKind.Antigravity),
            new FolderPin(@"D:\Projects\other"),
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