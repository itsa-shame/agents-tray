using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Core.Services.Subscriptions.Protection;

namespace AgentsTray.Core.Tests.Services.Subscriptions;

/// <summary>A server-mode backend's token key: a 0600 file in the data folder.</summary>
public sealed class FileKeySourceTests : IDisposable
{
    private const string Token = "sk-ant-oat01-secret-value-0123456789";

    private readonly TempDir _dir = new();
    private readonly AppPaths _paths;

    public FileKeySourceTests()
    {
        _paths = new AppPaths(_dir.Combine("data"));
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void The_key_is_made_once_as_64_hex_digits_and_round_trips_tokens()
    {
        var protector = TokenProtectors.ForServer(_paths);

        var first = protector.Protect(Token);
        var key = File.ReadAllText(_paths.TokenKeyFile);

        Assert.Matches("^[0-9A-F]{64}$", key);
        Assert.Equal(Token, TokenProtectors.ForServer(_paths).Unprotect(first));
        protector.Protect(Token);
        Assert.Equal(key, File.ReadAllText(_paths.TokenKeyFile));
        Assert.DoesNotContain(Token, key);
    }

    [Fact]
    public void Without_a_key_file_a_stored_token_cannot_be_read()
    {
        var stored = TokenProtectors.ForServer(_paths).Protect(Token);
        File.Delete(_paths.TokenKeyFile);

        var failure = Assert.Throws<TokenProtectionException>(() => TokenProtectors.ForServer(_paths).Unprotect(stored));

        Assert.Contains("no key file", failure.Message);
    }

    [Fact]
    public void A_file_that_holds_no_key_is_refused()
    {
        _dir.Write("data/token.key", "not a key");

        Assert.Throws<TokenProtectionException>(() => new FileKeySource(_paths.TokenKeyFile).GetOrCreateKey());
    }

    [Fact]
    public void On_linux_the_key_file_is_0600_and_one_others_may_read_is_refused()
    {
        if (OperatingSystem.IsWindows()) return;

        var source = new FileKeySource(_paths.TokenKeyFile);
        source.GetOrCreateKey();
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(_paths.TokenKeyFile));

        File.SetUnixFileMode(_paths.TokenKeyFile, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
        var failure = Assert.Throws<TokenProtectionException>(() => source.GetExistingKey());
        Assert.Contains("0600", failure.Message);
    }

    [Fact]
    public void Without_openssl_protection_refuses_instead_of_aborting()
    {
        var protector = new RefusingTokenProtector(OpenSsl.MissingMessage);

        Assert.Equal(OpenSsl.MissingMessage, Assert.Throws<MissingLibraryException>(() => protector.Protect(Token)).Message);
        Assert.Throws<MissingLibraryException>(() => protector.Unprotect("v1:x"));
    }
}
