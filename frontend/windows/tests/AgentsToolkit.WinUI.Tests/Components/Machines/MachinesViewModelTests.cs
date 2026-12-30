using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

public class MachinesViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly Machine Build = Machine.Server("build-box", "build box",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", @"C:\Users\user\.ssh\id_ed25519"), "0.10.0+abc1234") with
    {
        Connection = new MachineConnection(MachineConnectionState.Connected, Now)
    };

    private static readonly Machine Lab = Machine.Server("lab", "lab", new SshEndpoint("198.51.100.7", 2222, "agents-toolkit", null)) with
    {
        Connection = new MachineConnection(MachineConnectionState.Unreachable, Now) { Problem = ServerProblem.Unreachable }
    };

    private readonly FakeMachineActions _actions = new();
    private readonly List<(SettingsPageId Page, string? Machine)> _shown = [];
    private readonly List<SheetViewModel> _sheets = [];

    private MachinesViewModel Page()
    {
        var page = new MachinesViewModel(_actions, En, (page, machine) => _shown.Add((page, machine)), _sheets.Add);
        page.ShowMachines([Machine.Local("workstation"), Build, Lab]);
        return page;
    }

    [Fact]
    public void The_table_lists_this_computer_first_then_each_server_with_address_and_state()
    {
        var page = Page();

        Assert.Equal(["This computer (workstation)", "build box", "lab"], page.Rows.Select(row => row.Name));
        Assert.Equal(["", "agents-toolkit@203.0.113.10", "agents-toolkit@198.51.100.7:2222"], page.Rows.Select(row => row.Address));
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
        page.FoldersCommand.Execute(null);
        Assert.Equal("Folders on build box", page.FoldersLink);
        Assert.Equal(
        [
            (SettingsPageId.Subscriptions, "build-box"), (SettingsPageId.Versions, "build-box"),
            (SettingsPageId.FolderSync, "build-box")
        ], _shown);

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
    public void Update_opens_its_sheet_which_runs_it_and_says_when_it_is_done()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var page = Page();
        page.Select("build-box");

        page.UpdateCommand.Execute(null);
        var sheet = Assert.IsType<UpdateSheetViewModel>(Assert.Single(_sheets));
        Assert.False(page.ShowsUpdate);
        Assert.Equal("Update", sheet.PrimaryText);
        Assert.Equal("Cancel", sheet.CloseText);

        sheet.PrimaryCommand.Execute(null);
        Assert.True(page.ShowsUpdate);
        Assert.False(page.CanUpdate);
        Assert.False(page.CanRemove);
        Assert.Null(sheet.PrimaryText);
        Assert.Equal("Close", sheet.CloseText);

        _actions.Run.SetResult(new MachineRunOutcome { Machine = Build });
        Assert.Equal("build box is updated.", page.UpdateDoneText);
        Assert.Null(sheet.PrimaryText);
        page.Select("lab");
        Assert.False(page.ShowsUpdate);
    }

    [Fact]
    public void A_closed_update_sheet_leaves_the_run_going_and_opens_on_it_again()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var page = Page();
        page.Select("build-box");
        page.UpdateCommand.Execute(null);
        _sheets[0].PrimaryCommand.Execute(null);

        _sheets[0].CloseCommand.Execute(null);
        Assert.True(page.ShowsUpdate);
        Assert.False(page.CanUpdate);
        Assert.True(page.CanOpenUpdate);

        page.UpdateCommand.Execute(null);
        Assert.Equal(2, _sheets.Count);
        Assert.Null(_sheets[1].PrimaryText);
    }
}
