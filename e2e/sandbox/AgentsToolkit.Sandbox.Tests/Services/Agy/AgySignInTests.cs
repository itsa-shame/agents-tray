using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Services.Agy;
using AgentsToolkit.Sandbox.Storage.Agy;

namespace AgentsToolkit.Sandbox.Tests.Services.Agy;

public sealed class AgySignInTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("agy-sign-in-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public async Task With_a_login_in_its_folder_agy_starts_without_signing_in()
    {
        using var terminal = new TerminalCapture();
        var home = new AgyHome(_folder.FullName);
        Directory.CreateDirectory(home.CliDir);
        await File.WriteAllTextAsync(home.TokenFile, """{"access_token":"emulated"}""");
        using var cloud = new Cloud(null);

        Assert.True(await new AgySignIn(cloud, home, terminal.Logger<AgySignIn>()).EnsureAsync());
        Assert.Equal("""{"access_token":"emulated"}""", await File.ReadAllTextAsync(home.TokenFile));
        Assert.Empty(terminal.Output);
    }

    [Fact]
    public async Task Without_a_token_endpoint_the_sign_in_fails_and_leaves_no_login()
    {
        using var terminal = new TerminalCapture();
        var home = new AgyHome(_folder.FullName);
        using var cloud = new Cloud(null);

        Assert.False(await new AgySignIn(cloud, home, terminal.Logger<AgySignIn>()).EnsureAsync());
        Assert.StartsWith("Sign in with Google to use Antigravity.\n", terminal.Output);
        Assert.Equal("Sign-in failed.\n", terminal.Errors);
        Assert.False(File.Exists(home.TokenFile));
    }
}
