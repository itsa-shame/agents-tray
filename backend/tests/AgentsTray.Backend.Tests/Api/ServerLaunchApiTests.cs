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
        var error = await Assert.ThrowsAsync<BackendException>(() => call(new ServerLaunchApi(TestCommands.For("/home/user"))));

        Assert.Equal(BackendErrorCode.Unsupported, error.Code);
        Assert.StartsWith("A server has no desktop: ", error.Message, StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(what));
    }
}
