using AgentsTray.Core.IO;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Core.Services.Subscriptions.Protection;

namespace AgentsTray.Core.Tests.Services.Subscriptions;

public class KeyStoreTokenProtectorTests
{
    private const string Token = "sk-ant-oat01-secret-value-0123456789";

    [Fact]
    public void Keychain_creates_the_key_once_and_round_trips_tokens()
    {
        var store = new FakeStore();
        var runner = new FakeRunner(store.Answer);
        var protector = new AesGcmTokenProtector(new KeychainKeySource(runner));

        var first = protector.Protect(Token);
        var second = protector.Protect(Token);

        Assert.StartsWith("v1:", first);
        Assert.DoesNotContain("secret", first);
        Assert.NotEqual(first, second); // a fresh nonce each time
        Assert.Equal(Token, protector.Unprotect(first));
        Assert.Equal(Token, protector.Unprotect(second));
        Assert.Single(runner.Calls, call => call.Spec.Arguments.Contains("-i"));
    }

    [Fact]
    public void The_key_travels_through_stdin_never_the_command_line()
    {
        var store = new FakeStore();
        var runner = new FakeRunner(store.Answer);
        new AesGcmTokenProtector(new KeychainKeySource(runner)).Protect(Token);

        var write = Assert.Single(runner.Calls, call => call.Input is not null);
        Assert.Equal(KeychainKeySource.SecurityTool, write.Spec.FileName);
        Assert.Equal(["-i"], write.Spec.Arguments);
        Assert.Contains(store.Hex!, write.Input);
        Assert.All(runner.Calls, call => Assert.DoesNotContain(store.Hex!, string.Join(' ', call.Spec.Arguments)));
        Assert.Equal(
            ["find-generic-password", "-s", "AgentsTray", "-a", "token-key", "-w"],
            runner.Calls[0].Spec.Arguments);
    }

    [Fact]
    public void Secret_service_uses_secret_tool_with_the_key_on_stdin()
    {
        var store = new FakeStore();
        var runner = new FakeRunner(store.Answer);
        var protector = new AesGcmTokenProtector(new SecretServiceKeySource(runner));

        Assert.Equal(Token, protector.Unprotect(protector.Protect(Token)));
        var write = Assert.Single(runner.Calls, call => call.Input is not null);
        Assert.Equal("secret-tool", write.Spec.FileName);
        Assert.Equal(["store", "--label=Agents tray", "service", "AgentsTray", "account", "token-key"],
            write.Spec.Arguments);
        Assert.Equal(store.Hex, write.Input);
    }

    [Fact]
    public void A_store_that_refuses_or_forgets_the_key_is_reported()
    {
        var refusing = new AesGcmTokenProtector(new KeychainKeySource(new FakeRunner((spec, _) =>
            spec.Arguments.Contains("-i")
                ? FakeRunner.Fail(1, "User interaction is not allowed.\nmore")
                : FakeRunner.Fail(44))));
        var forgetting =
            new AesGcmTokenProtector(new SecretServiceKeySource(new FakeRunner((_, _) => FakeRunner.Ok("not-a-key"))));

        var refused = Assert.Throws<TokenProtectionException>(() => refusing.Protect(Token));
        Assert.Contains("User interaction is not allowed.", refused.Message);
        Assert.DoesNotContain("more", refused.Message);
        Assert.Throws<TokenProtectionException>(() => forgetting.Protect(Token));
    }

    [Fact]
    public void Decrypting_without_a_key_or_with_another_key_or_garbage_fails_clearly()
    {
        var store = new FakeStore();
        var protector = new AesGcmTokenProtector(new KeychainKeySource(new FakeRunner(store.Answer)));
        var sealedToken = protector.Protect(Token);

        var otherStore = new FakeStore();
        var other = new AesGcmTokenProtector(new KeychainKeySource(new FakeRunner(otherStore.Answer)));
        Assert.Throws<TokenProtectionException>(() => other.Unprotect(sealedToken)); // no key there yet
        other.Protect(Token);
        Assert.Throws<TokenProtectionException>(() => other.Unprotect(sealedToken)); // a different key

        Assert.Throws<TokenProtectionException>(() => protector.Unprotect("AQIDBA==")); // DPAPI-style, no prefix
        Assert.Throws<TokenProtectionException>(() => protector.Unprotect("v1:%%%"));
        Assert.Throws<TokenProtectionException>(() => protector.Unprotect("v1:AAAA"));
    }

    [Fact]
    public void Only_a_64_character_hex_key_is_accepted()
    {
        Assert.NotNull(CommandKeySource.ParseKey(new string('a', 64) + "\n"));
        Assert.Null(CommandKeySource.ParseKey(new string('a', 63)));
        Assert.Null(CommandKeySource.ParseKey(new string('z', 64)));
    }

    [Fact]
    public void Each_os_gets_its_protector()
    {
        var runner = new FakeRunner((_, _) => FakeRunner.Ok());
        Assert.IsType<AesGcmTokenProtector>(TokenProtectors.For(HostOs.MacOS, runner));
        Assert.IsType<AesGcmTokenProtector>(TokenProtectors.For(HostOs.Linux, runner));
        if (OperatingSystem.IsWindows())
            Assert.IsType<DpapiTokenProtector>(TokenProtectors.For(HostOs.Windows, runner));
    }

    /// <summary>A key store that keeps one hex key, like the Keychain or the Secret Service would.</summary>
    private sealed class FakeStore
    {
        public string? Hex { get; set; }

        public CommandResult Answer(ProcessStartSpec spec, string? input)
        {
            var isWrite = spec.Arguments.Contains("-i") || spec.Arguments.Contains("store");
            if (isWrite)
            {
                Hex = input!.Contains("-w ", StringComparison.Ordinal) ? input.Split("-w ")[1].Trim() : input.Trim();
                return FakeRunner.Ok();
            }

            return Hex is null
                ? FakeRunner.Fail(44, "The specified item could not be found in the keychain.")
                : FakeRunner.Ok(Hex + "\n");
        }
    }
}