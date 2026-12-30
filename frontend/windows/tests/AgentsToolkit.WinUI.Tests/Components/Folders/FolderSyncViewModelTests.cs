using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Folders;

public class FolderSyncViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly Machine Build = Machine.Server("build-box", "build box",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null), "0.10.0+abc1234") with
    {
        Connection = new MachineConnection(MachineConnectionState.Connected, Now)
    };

    private static readonly Machine Lab = Machine.Server("lab", "lab", new SshEndpoint("198.51.100.7", 2222, "agents-toolkit", null)) with
    {
        Connection = new MachineConnection(MachineConnectionState.Unreachable, Now) { Problem = ServerProblem.Unreachable }
    };

    private static readonly IReadOnlyList<FolderState> Folders =
    [
        new FolderState("build-box", @"D:\Projects\site", "/home/agents-toolkit/projects/site-1", FolderActivity.InStep)
        {
            Repository = true,
            SyncedAt = Now.AddMinutes(-4),
            SyncedFrom = FolderSource.Server,
            HistoryMovedAt = Now.AddMinutes(-37),
            HistoryMovedFrom = FolderSource.Local,
            ExchangedAt = Now.AddMinutes(-2)
        },
        new FolderState("build-box", @"D:\Projects\api", "/home/agents-toolkit/projects/api-2", FolderActivity.Paused),
        new FolderState("lab", @"D:\Projects\docs", "/home/agents-toolkit/projects/docs-3", FolderActivity.InStep)
        {
            SyncedAt = Now.AddHours(-26),
            SyncedFrom = FolderSource.Local
        }
    ];

    private readonly FakeFolderActions _actions = new();
    private int _machinesShown;

    private FolderSyncViewModel Page(params Machine[] servers)
    {
        var page = new FolderSyncViewModel(_actions, En, () => _machinesShown++, _ => { }, new FixedTime(Now));
        page.ShowMachines([Machine.Local("workstation"), .. servers]);
        page.ShowFolders(Folders);
        return page;
    }

    [Fact]
    public void The_first_server_s_folders_list_with_their_state_and_last_synchronization()
    {
        var page = Page(Build, Lab);

        Assert.True(page.HasServers);
        Assert.Equal(["build box", "lab"], page.MachineOptions.Select(option => option.Text));
        Assert.Equal("build-box", page.SelectedMachine);
        Assert.Equal([@"D:\Projects\site", @"D:\Projects\api"], page.Rows.Select(row => row.LocalFolder));
        Assert.Equal(["in step", "paused: the server is unreachable"], page.Rows.Select(row => row.State));
        Assert.Equal([StateLevel.Normal, StateLevel.Caution], page.Rows.Select(row => row.Level));
        Assert.Equal(["11:56, from the server", "—"], page.Rows.Select(row => row.Synced));
        Assert.True(page.Rows[0].IsSelected);
        Assert.Equal(@"D:\Projects\site", page.Details.Folder?.LocalFolder);
        Assert.Equal("11:56 (4m ago), changes came from the server", page.Details.FilesText);
        Assert.Equal("11:23 (37m ago), branches and tags came from this computer; checked 2m ago",
            page.Details.HistoryText);
    }

    [Fact]
    public void Another_server_shows_its_folders_and_says_why_nothing_can_be_added_while_it_is_away()
    {
        var page = Page(Build, Lab);
        Assert.True(page.CanMapFolder);
        Assert.False(page.HasMachineNote);

        page.ChooseMachineCommand.Execute("lab");

        Assert.Equal("lab", page.SelectedMachine);
        Assert.Equal([@"D:\Projects\docs"], page.Rows.Select(row => row.LocalFolder));
        Assert.Equal(["2026-11-16 10:00, from this computer"], page.Rows.Select(row => row.Synced));
        Assert.False(page.CanMapFolder);
        Assert.StartsWith("lab is not connected: unreachable", page.MachineNote, StringComparison.Ordinal);
        page.AddCommand.Execute(null);
        Assert.Empty(_actions.Mapped);

        page.ChooseMachineCommand.Execute("build-box");
        page.AddCommand.Execute(null);
        Assert.Equal(["build-box"], _actions.Mapped);
    }

    [Fact]
    public void A_card_s_mark_opens_its_mapping_and_a_click_selects_another()
    {
        var page = Page(Build, Lab);

        page.ShowFolder("build-box", @"D:\Projects\api");
        Assert.Equal([false, true], page.Rows.Select(row => row.IsSelected));
        Assert.Equal(@"D:\Projects\api", page.Details.Folder?.LocalFolder);
        Assert.Equal(En.FilesNotSyncedYet, page.Details.FilesText);
        Assert.Equal(En.HistoryNotRepository, page.Details.HistoryText);

        page.Rows[0].Select.Execute(page.Rows[0].LocalFolder);
        Assert.Equal([true, false], page.Rows.Select(row => row.IsSelected));

        page.ShowFolder("lab", @"D:\Projects\docs");
        Assert.Equal("lab", page.SelectedMachine);
        Assert.Equal(@"D:\Projects\docs", page.Details.Folder?.LocalFolder);
    }

    [Fact]
    public void A_server_that_went_leaves_the_first_one_shown_and_no_server_leads_to_machines()
    {
        var page = Page(Build, Lab);
        page.ChooseMachineCommand.Execute("lab");

        page.ShowMachines([Machine.Local("workstation"), Build]);
        Assert.Equal("build-box", page.SelectedMachine);
        Assert.Equal(2, page.Rows.Count);

        page.ShowMachines([Machine.Local("workstation")]);
        Assert.True(page.HasNoServers);
        Assert.Empty(page.Rows);
        Assert.False(page.Details.HasFolder);
        Assert.False(page.CanMapFolder);
        page.MachinesCommand.Execute(null);
        Assert.Equal(1, _machinesShown);
    }
}
