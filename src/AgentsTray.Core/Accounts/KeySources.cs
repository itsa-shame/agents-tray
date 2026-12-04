using System.Globalization;
using System.Security.Cryptography;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Accounts;

/// <summary>The 256-bit key that encrypts subscription tokens, kept by the operating system for the user.</summary>
public interface IKeySource
{
    /// <summary>The key; creates and stores it on first use.</summary>
    byte[] GetOrCreateKey();

    /// <summary>The key; throws <see cref="TokenProtectionException" /> when there is none.</summary>
    byte[] GetExistingKey();
}

/// <summary>
///     Shared by the macOS and Linux key stores: the key is a 64-character hex string; reading prints it
///     on stdout, writing passes it through stdin, so it never appears on a command line.
/// </summary>
public abstract class CommandKeySource(ICommandRunner runner) : IKeySource
{
    public const int KeyBytes = 32;
    protected const string Service = "AgentsTray";
    protected const string Account = "token-key";

    protected ICommandRunner Runner { get; } = runner;

    protected abstract string StoreName { get; }

    public byte[] GetOrCreateKey()
    {
        if (TryRead() is { } existing) return existing;

        var key = RandomNumberGenerator.GetBytes(KeyBytes);
        var written = Write(Convert.ToHexString(key));
        if (!written.Succeeded)
            throw new TokenProtectionException(
                $"Could not store the encryption key in {StoreName}: {Brief(written.Error)}");

        // Read back: some stores report success without keeping the item.
        return TryRead() ?? throw new TokenProtectionException($"{StoreName} did not keep the encryption key.");
    }

    public byte[] GetExistingKey()
    {
        return TryRead() ??
               throw new TokenProtectionException(
                   $"There is no encryption key in {StoreName}; add the subscription again.");
    }

    protected abstract CommandResult Read();

    protected abstract CommandResult Write(string hexKey);

    internal static byte[]? ParseKey(string output)
    {
        var text = output.Trim();
        if (text.Length != KeyBytes * 2 || !text.All(Uri.IsHexDigit)) return null;

        return Convert.FromHexString(text);
    }

    private byte[]? TryRead()
    {
        var result = Read();
        return result.Succeeded ? ParseKey(result.Output) : null;
    }

    private static string Brief(string error)
    {
        var line = error.Split('\n', 2)[0].Trim();
        return line.Length == 0 ? "no details" : line;
    }
}

/// <summary>
///     macOS Keychain through /usr/bin/security. The item is created by the security tool itself, so the
///     tray app and the CLI (both reading through it) get the key without a Keychain prompt.
/// </summary>
public sealed class KeychainKeySource(ICommandRunner runner) : CommandKeySource(runner)
{
    public const string SecurityTool = "/usr/bin/security";

    protected override string StoreName => "the macOS Keychain";

    protected override CommandResult Read()
    {
        return Runner.Run(
            ProcessStartSpec.Of(SecurityTool, "find-generic-password", "-s", Service, "-a", Account, "-w"));
    }

    /// <summary>"security -i" reads its commands from stdin; the hex key has no spaces to quote.</summary>
    protected override CommandResult Write(string hexKey)
    {
        return Runner.Run(ProcessStartSpec.Of(SecurityTool, "-i"),
            string.Create(CultureInfo.InvariantCulture,
                $"add-generic-password -U -s {Service} -a {Account} -l \"Agents tray\" -w {hexKey}\n"));
    }
}

/// <summary>
///     Linux Secret Service (GNOME Keyring, KWallet, KeePassXC) through secret-tool, which reads the secret from
///     stdin.
/// </summary>
public sealed class SecretServiceKeySource(ICommandRunner runner) : CommandKeySource(runner)
{
    public const string SecretTool = "secret-tool";

    protected override string StoreName => "the Secret Service (secret-tool)";

    protected override CommandResult Read()
    {
        return Runner.Run(ProcessStartSpec.Of(SecretTool, "lookup", "service", Service, "account", Account));
    }

    protected override CommandResult Write(string hexKey)
    {
        return Runner.Run(
            ProcessStartSpec.Of(SecretTool, "store", "--label=Agents tray", "service", Service, "account", Account),
            hexKey);
    }
}

public static class TokenProtectors
{
    /// <summary>DPAPI on Windows; AES-GCM with a Keychain or Secret Service key elsewhere.</summary>
    public static ITokenProtector For(HostOs os, ICommandRunner runner)
    {
        return os switch
        {
            HostOs.Windows when OperatingSystem.IsWindows() => new DpapiTokenProtector(),
            HostOs.MacOS => new AesGcmTokenProtector(new KeychainKeySource(runner)),
            HostOs.Linux => new AesGcmTokenProtector(new SecretServiceKeySource(runner)),
            _ => throw new PlatformNotSupportedException($"No token protection for {os} on this machine.")
        };
    }

    public static ITokenProtector ForCurrentHost()
    {
        return For(Host.Current, new ProcessCommandRunner());
    }
}