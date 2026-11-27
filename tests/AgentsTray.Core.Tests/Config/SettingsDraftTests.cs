using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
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
