using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Services.Claude;

namespace AgentsToolkit.Sandbox.Tests.Services.Claude;

public sealed class ClaudeInstallerTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-claude-installer-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public async Task A_channel_the_bucket_does_not_answer_fails_with_claude_codes_message_and_installs_nothing()
    {
        using var cloud = new Cloud(null);
        var installer = new ClaudeInstaller(cloud, _folder.FullName);

        var result = await installer.InstallAsync("2.1.0", "latest");

        Assert.False(result.Installed);
        Assert.Equal("Could not resolve the version for 'latest'.", result.Error);
        Assert.False(File.Exists(installer.Launcher));
    }

    [Fact]
    public void The_platform_is_named_as_the_release_paths_name_it()
    {
        Assert.Matches("^(win32|darwin|linux)-(x64|arm64)$", ClaudeInstaller.Platform());
    }
}
