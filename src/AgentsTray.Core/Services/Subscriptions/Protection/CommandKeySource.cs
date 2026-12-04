using System.Security.Cryptography;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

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