using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Folders;

public class MutagenViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly MutagenInfo Running = new("0.18.1")
    {
        Installed = true,
        Executable = @"C:\Users\user\AppData\Local\AgentsToolkit\mutagen\0.18.1\mutagen.exe",
        DataFolder = @"C:\Users\user\AppData\Local\AgentsToolkit\mutagen\data",
        DaemonRunning = true,
        Sessions =
        [
            new MutagenSessionInfo("at-1111", "sync_aaaa", "watching")
            {
                MachineId = "build-box", LocalFolder = @"D:\Projects\site", ServerConnected = true, SuccessfulCycles = 42,
                LocalFiles = 1204, LocalBytes = 18_402_117, ServerFiles = 1204, ServerBytes = 18_402_117
            },
            new MutagenSessionInfo("at-2222", "sync_bbbb", "staging-beta")
            {
                MachineId = "build-box", LocalFolder = @"D:\Projects\api", ServerConnected = true, Conflicts = 2,
                LocalFiles = 300, LocalBytes = 12_000_000, ServerFiles = 120, ServerBytes = 3_400_000
            },
            new MutagenSessionInfo("at-3333", "sync_cccc", "connecting-beta")
            {
                MachineId = "lab", LocalFolder = @"D:\Projects\docs", LastError = "unable to connect"
            },
            new MutagenSessionInfo("at-4444", "sync_dddd", "watching") { Paused = true, ServerConnected = true }
        ]
    };

    private readonly FakeFolderActions _actions = new();

    private MutagenViewModel Page()
    {
        var page = new MutagenViewModel(_actions, En);
        page.ShowMachines([
            Machine.Local("workstation"),
            Machine.Server("build-box", "build box", new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null))
        ]);
        return page;
    }

    [Fact]
    public void The_facts_show_once_they_are_read()
    {
        var page = Page();
        Assert.False(page.HasInfo);
        Assert.False(page.HasNoSessions);

        page.Show(Running);

        Assert.True(page.HasInfo);
        Assert.Equal("0.18.1", page.VersionText);
        Assert.Equal("running", page.DaemonText);
        Assert.Equal(Running.Executable, page.ProgramText);
        Assert.Equal(Running.DataFolder, page.DataFolderText);
        Assert.False(page.HasError);
        Assert.True(page.HasSessions);
    }

    [Fact]
    public void A_session_shows_its_folder_server_status_and_what_each_side_counted()
    {
        var page = Page();
        page.Show(Running);

        Assert.Equal(["mutagen-session:at-1111", "mutagen-session:at-2222", "mutagen-session:at-3333", "mutagen-session:at-4444"],
            page.Rows.Select(row => row.RowId));
        Assert.Equal([@"D:\Projects\site", @"D:\Projects\api", @"D:\Projects\docs", "no folder in the tray"],
            page.Rows.Select(row => row.Folder));
        // A server the list has shows by its name, another by its id.
        Assert.Equal(["build box", "build box", "lab", ""], page.Rows.Select(row => row.Server));
        Assert.Equal(
            ["watching", "staging-beta, 2 conflicts", "connecting-beta, server not connected", "watching, paused"],
            page.Rows.Select(row => row.Status));
        Assert.Equal([StateLevel.Normal, StateLevel.Critical, StateLevel.Caution, StateLevel.Caution],
            page.Rows.Select(row => row.Level));
        Assert.Equal(["42", "0", "0", "0"], page.Rows.Select(row => row.Cycles));
        Assert.Equal("at-1111 · sync_aaaa · here: 1204 files, 18.4 MB · server: 1204 files, 18.4 MB", page.Rows[0].Detail);
        Assert.Equal("at-2222 · sync_bbbb · here: 300 files, 12 MB · server: 120 files, 3.4 MB", page.Rows[1].Detail);
        Assert.EndsWith(" · unable to connect", page.Rows[2].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Before_the_first_folder_mutagen_is_not_downloaded_and_its_daemon_does_not_run()
    {
        var page = Page();

        page.Show(new MutagenInfo("0.18.1") { Executable = @"C:\AgentsToolkit\mutagen\0.18.1\mutagen.exe" });

        Assert.Equal("0.18.1 (not downloaded yet)", page.VersionText);
        Assert.Equal(En.MutagenDaemonStopped, page.DaemonText);
        Assert.True(page.HasNoSessions);
        Assert.False(page.HasSessions);
    }

    [Fact]
    public async Task A_read_shows_the_backend_s_answer_and_says_when_it_has_none()
    {
        var page = Page();
        _actions.Mutagen = Running with { Error = "daemon is busy\n" };

        await page.ReadAsync();
        Assert.Equal(4, page.Rows.Count);
        Assert.Equal("Mutagen's sessions could not be read: daemon is busy", page.Error);

        _actions.Mutagen = null;
        await page.ReadAsync();
        Assert.Equal($"{En.ActionError}: no backend", page.Error);
        // What was read before stays on the page.
        Assert.Equal(4, page.Rows.Count);

        _actions.Mutagen = Running;
        page.RefreshCommand.Execute(null);
        Assert.False(page.HasError);
    }
}
