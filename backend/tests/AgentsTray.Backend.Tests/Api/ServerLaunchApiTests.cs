using AgentsTray.Backend.Api;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Tests.Api;

public sealed class ServerLaunchApiTests
{
    private static readonly AgentInstall Install =
        new(AgentKind.Claude, InstallMethod.Native, "/home/user/.local/bin/claude", "2.1.3");

    public static TheoryData<string, Func<ServerLaunchApi, Task>> Calls => new()
    {
        { "launch", api => api.LaunchAsync(new LaunchRequest("/home/user", "main", null)) },
        { "setup-token", api => api.SetupTokenAsync(null) },
        { "install", api => api.InstallAsync(null, AgentKind.Codex, InstallMethod.Npm) },
        { "switch", api => api.SwitchAsync(Install, "2.1.4") },
        { "uninstall", api => api.UninstallAsync(Install) },
        { "open folder", api => api.OpenFolderAsync("/home/user") },
        { "open data folder", api => api.OpenDataFolderAsync() },
        { "automatic terminal", api => api.AutomaticTerminalAsync() },
        { "apps", api => api.AppsAsync(true) },
        { "install helper", api => api.InstallHelperAsync("vscode") }
    };

    [Theory]
    [MemberData(nameof(Calls))]
    public async Task Every_desktop_part_is_refused_as_unsupported_before_anything_runs(string what,
        Func<ServerLaunchApi, Task> call)
    {
        var error = await Assert.ThrowsAsync<BackendException>(() => call(new ServerLaunchApi(TestCommands.For("/home/user"), new Core.Services.ServerSessions.ServerProjects("/home/user"))));

        Assert.Equal(BackendErrorCode.Unsupported, error.Code);
        Assert.StartsWith("A server has no desktop: ", error.Message, StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(what));
    }

    [Fact]
    public async Task A_folder_s_copy_is_made_under_the_service_user_s_projects_and_a_bad_name_refused()
    {
        var home = Path.Combine(Path.GetTempPath(), "at-r5-projects-" + Guid.NewGuid().ToString("N"));
        try
        {
            var api = new ServerLaunchApi(TestCommands.For(home), new Core.Services.ServerSessions.ServerProjects(home));

            var folder = await api.PrepareFolderAsync("site-0a1b2c3d");
            var refused = await Assert.ThrowsAsync<BackendException>(() => api.PrepareFolderAsync("../site-0a1b2c3d"));

            Assert.Equal(Path.Combine(home, "projects", "site-0a1b2c3d"), folder);
            Assert.True(Directory.Exists(folder));
            Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
        }
        finally
        {
            if (Directory.Exists(home)) Directory.Delete(home, true);
        }
    }
}
