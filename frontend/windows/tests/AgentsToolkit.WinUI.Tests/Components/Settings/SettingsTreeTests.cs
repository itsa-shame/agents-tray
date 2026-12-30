using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class SettingsTreeTests
{
    private static readonly IReadOnlyList<SettingsNode> Full = SettingsTree.For(TerminalSetting.WindowsTerminal, true);
    private static readonly IReadOnlyList<SettingsNode> Plain = SettingsTree.For(TerminalSetting.None, false);

    [Fact]
    public void The_tree_lists_sections_before_their_pages_and_follows_what_the_platform_has()
    {
        Assert.Equal(
            [
                SettingsPageId.Appearance, SettingsPageId.Language, SettingsPageId.Tiles, SettingsPageId.System,
                SettingsPageId.Agents, SettingsPageId.Subscriptions, SettingsPageId.Versions,
                SettingsPageId.Configurations, SettingsPageId.Telemetry, SettingsPageId.Memory, SettingsPageId.Toolkit, SettingsPageId.Mcp,
                SettingsPageId.Machines,
                SettingsPageId.FolderSync, SettingsPageId.Mutagen,
                SettingsPageId.Launch, SettingsPageId.Method, SettingsPageId.Folders, SettingsPageId.Terminal,
                SettingsPageId.History, SettingsPageId.Shortcuts
            ],
            Full.Select(node => node.Page));
        Assert.Equal(
            [
                SettingsPageId.Appearance, SettingsPageId.Language, SettingsPageId.Tiles, SettingsPageId.System,
                SettingsPageId.Agents, SettingsPageId.Subscriptions, SettingsPageId.Versions,
                SettingsPageId.Configurations, SettingsPageId.Telemetry, SettingsPageId.Memory, SettingsPageId.Toolkit, SettingsPageId.Mcp,
                SettingsPageId.Machines,
                SettingsPageId.FolderSync,
                SettingsPageId.Mutagen, SettingsPageId.Launch, SettingsPageId.Method,
                SettingsPageId.Folders, SettingsPageId.History
            ],
            Plain.Select(node => node.Page));
    }

    [Fact]
    public void Linux_has_the_emulator_page_under_launch_instead_of_windows_terminal()
    {
        var linux = SettingsTree.For(TerminalSetting.Emulator, false);

        Assert.Equal([SettingsPageId.Launch, SettingsPageId.TerminalApp], SettingsTree.Path(linux, SettingsPageId.TerminalApp));
        Assert.Null(SettingsTree.Find(linux, SettingsPageId.Terminal));
        Assert.Null(SettingsTree.Find(Full, SettingsPageId.TerminalApp));
    }

    [Fact]
    public void Sections_are_groups_one_level_above_their_pages()
    {
        var language = Full.Single(node => node.Page == SettingsPageId.Language);
        var appearance = Full.Single(node => node.Page == SettingsPageId.Appearance);
        var agents = Full.Single(node => node.Page == SettingsPageId.Agents);
        var subscriptions = Full.Single(node => node.Page == SettingsPageId.Subscriptions);

        Assert.Equal((SettingsPageId.Appearance, 1, false), (language.Parent, language.Depth, language.IsGroup));
        Assert.Equal((null, 0, true), (appearance.Parent, appearance.Depth, appearance.IsGroup));
        Assert.Equal((null, 0, true), (agents.Parent, agents.Depth, agents.IsGroup));
        Assert.Equal((SettingsPageId.Agents, 1, false),
            (subscriptions.Parent, subscriptions.Depth, subscriptions.IsGroup));
    }

    [Fact]
    public void The_path_runs_from_the_top_section_to_the_page()
    {
        Assert.Equal([SettingsPageId.Appearance, SettingsPageId.Language],
            SettingsTree.Path(Full, SettingsPageId.Language));
        Assert.Equal([SettingsPageId.Launch, SettingsPageId.Terminal],
            SettingsTree.Path(Full, SettingsPageId.Terminal));
        Assert.Equal([SettingsPageId.Agents, SettingsPageId.Versions],
            SettingsTree.Path(Full, SettingsPageId.Versions));
        Assert.Equal([SettingsPageId.History], SettingsTree.Path(Full, SettingsPageId.History));
        Assert.Empty(SettingsTree.Path(Plain, SettingsPageId.Terminal));
    }

    [Fact]
    public void A_section_lists_the_pages_under_it()
    {
        Assert.Equal([SettingsPageId.Method, SettingsPageId.Folders, SettingsPageId.Terminal],
            SettingsTree.Children(Full, SettingsPageId.Launch));
        Assert.Equal([SettingsPageId.Method, SettingsPageId.Folders], SettingsTree.Children(Plain, SettingsPageId.Launch));
        Assert.Equal(
            [
                SettingsPageId.Subscriptions, SettingsPageId.Versions, SettingsPageId.Configurations, SettingsPageId.Telemetry, SettingsPageId.Memory,
                SettingsPageId.Toolkit, SettingsPageId.Mcp
            ],
            SettingsTree.Children(Full, SettingsPageId.Agents));
        Assert.Empty(SettingsTree.Children(Full, SettingsPageId.History));
    }

    [Fact]
    public void Ancestors_run_from_the_parent_up()
    {
        Assert.Equal([SettingsPageId.Appearance], SettingsTree.Ancestors(Full, SettingsPageId.System));
        Assert.Empty(SettingsTree.Ancestors(Full, SettingsPageId.Shortcuts));
    }

    [Fact]
    public void The_first_page_with_settings_opens_by_default()
    {
        Assert.Equal(SettingsPageId.Language, SettingsTree.FirstPage(Full));
    }
}