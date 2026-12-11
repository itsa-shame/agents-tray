using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;
using AgentsTray.Domain.Machines;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Components.Folders.ViewModels;
using AgentsTray.WinUI.Components.Machines.ViewModels;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Tests.Components.Machines;

public class MachinesViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly Machine Build = Machine.Server("build-box", "build box",
        new SshEndpoint("203.0.113.10", 22, "agents-tray", @"C:\Users\user\.ssh\id_ed25519"), "0.10.0+abc1234") with
    {
        Connection = new MachineConnection(MachineConnectionState.Connected, Now)
    };

    private static readonly Machine Lab = Machine.Server("lab", "lab", new SshEndpoint("198.51.100.7", 2222, "agents-tray", null)) with
    {
        Connection = new MachineConnection(MachineConnectionState.Unreachable, Now) { Problem = ServerProblem.Unreachable }
    };

    private readonly FakeMachineActions _actions = new();
    private readonly FakeFolderActions _folders = new();
    private readonly List<(SettingsPageId Page, string? Machine)> _shown = [];

    private MachinesViewModel Page()
    {
        var page = new MachinesViewModel(_actions, _folders, En, (page, machine) => _shown.Add((page, machine)));
        page.ShowMachines([Machine.Local("workstation"), Build, Lab]);
        return page;
    }

    [Fact]
    public void The_table_lists_this_computer_first_then_each_server_with_address_and_state()
    {
        var page = Page();

        Assert.Equal(["This computer (workstation)", "build box", "lab"], page.Rows.Select(row => row.Name));
        Assert.Equal(["", "agents-tray@203.0.113.10", "agents-tray@198.51.100.7:2222"], page.Rows.Select(row => row.Address));
        Assert.Equal(["—", "connected", "unreachable"], page.Rows.Select(row => row.State));
        Assert.Equal([StateLevel.Normal, StateLevel.Normal, StateLevel.Critical], page.Rows.Select(row => row.Level));
        Assert.True(page.IsLocalSelected);
        Assert.False(page.CanRemove);
    }

    [Fact]
    public void A_selected_server_shows_its_link_address_key_and_build_and_links_to_its_pages()
    {
        var page = Page();
        page.Select("build-box");

        Assert.Equal("connected", page.ConnectionText);
        Assert.False(page.HasProblem);
        Assert.Equal(@"C:\Users\user\.ssh\id_ed25519", page.KeyText);
        Assert.Equal("0.10.0+abc1234", page.BuildText);
        Assert.True(page.CanUpdate);
        page.SubscriptionsCommand.Execute(null);
        page.InstallsCommand.Execute(null);
        Assert.Equal([(SettingsPageId.Subscriptions, "build-box"), (SettingsPageId.Versions, "build-box")], _shown);

        page.Select("lab");
        Assert.True(page.HasProblem);
        Assert.False(page.CanUpdate);
        Assert.True(page.CanClean);
        Assert.Equal(En.MachineKeyAgent, page.KeyText);
    }

    [Fact]
    public void A_rename_checks_the_name_before_it_asks_and_shows_the_backend_s_refusal()
    {
        var page = Page();
        page.Select("build-box");
        page.RenameCommand.Execute(null);
        var editor = page.Rows.Single(row => row.IsEditing).Editor!;

        editor.Name = "two\nlines";
        editor.SaveCommand.Execute(null);
        Assert.Equal(En.MachineNameInvalid, editor.Error);

        _actions.RenameError = "refused";
        editor.Name = "builder";
        editor.SaveCommand.Execute(null);
        Assert.Equal("refused", editor.Error);

        _actions.RenameError = null;
        editor.SaveCommand.Execute(null);
        Assert.DoesNotContain(page.Rows, row => row.IsEditing);
    }

    [Fact]
    public void An_update_runs_inline_and_says_when_it_is_done()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var page = Page();
        page.Select("build-box");

        page.UpdateCommand.Execute(null);
        Assert.True(page.ShowsUpdate);
        Assert.False(page.CanUpdate);
        Assert.False(page.CanRemove);

        _actions.Run.SetResult(new MachineRunOutcome { Machine = Build });
        Assert.Equal("build box is updated.", page.UpdateDoneText);
        page.Select("lab");
        Assert.False(page.ShowsUpdate);
    }

    [Fact]
    public void The_folders_of_the_selected_server_list_with_their_state_and_a_card_opens_one()
    {
        var page = Page();
        page.ShowFolders(
        [
            new FolderState("build-box", @"D:\Projects\site", "/home/agents-tray/projects/site-1", FolderActivity.InStep),
            new FolderState("build-box", @"D:\Projects\api", "/home/agents-tray/projects/api-2", FolderActivity.Paused),
            new FolderState("lab", @"D:\Projects\docs", "/home/agents-tray/projects/docs-3", FolderActivity.InStep)
        ]);

        page.ShowFolder("build-box", @"D:\Projects\api");
        Assert.True(page.CanUpdate);
        Assert.True(page.CanMapFolder);

        Assert.Equal([@"D:\Projects\site", @"D:\Projects\api"], page.FolderRows.Select(row => row.LocalFolder));
        Assert.Equal(["in step", "paused: the server is unreachable"], page.FolderRows.Select(row => row.State));
        Assert.True(page.FolderRows[1].IsSelected);
        Assert.Equal(@"D:\Projects\api", page.FolderDetails.Folder?.LocalFolder);
        page.Select("lab");
        Assert.Equal([@"D:\Projects\docs"], page.FolderRows.Select(row => row.LocalFolder));
    }

    private sealed class FakeFolderActions : IFoldersActions
    {
        public Task MapFolderAsync(string machineId) => Task.CompletedTask;

        public Task UnmapAsync(FolderState folder) => Task.CompletedTask;

        public Task<string?> SetIgnoresAsync(FolderState folder, IReadOnlyList<string> ignores) => Task.FromResult<string?>(null);

        public Task ResolveAsync(FolderState folder, FolderResolution resolution) => Task.CompletedTask;

        public Task ExchangeAsync(FolderState folder) => Task.CompletedTask;

        public void OpenFolder(string? folder)
        {
        }
    }
}
