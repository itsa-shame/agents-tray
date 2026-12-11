using System.Security.Cryptography;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Subscriptions.Models;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>
///     A server-mode backend's key (docs/remote-agents/PLAN.md, Server layout): a server has no key ring, so the key is
///     a file in the data folder, 64 hex digits, mode 0600 from its creation, read by its owner only: the protection the
///     agents' own sign-in files have there. A key file others may read is refused, as ssh refuses such a private key.
/// </summary>
public sealed class FileKeySource(string keyFile) : IKeySource
{
    public byte[] GetOrCreateKey()
    {
        if (TryRead() is { } existing) return existing;

        // Two processes may make it at once: the file that lands first is the key.
        PrivateFile.CreateNew(keyFile, Convert.ToHexString(RandomNumberGenerator.GetBytes(CommandKeySource.KeyBytes)));
        return TryRead() ?? throw new TokenProtectionException($"The key file {keyFile} could not be made.");
    }

    public byte[] GetExistingKey()
    {
        return TryRead() ??
               throw new TokenProtectionException(
                   $"There is no key file ({keyFile}); add the subscription again.");
    }

    private byte[]? TryRead()
    {
        string text;
        try
        {
            if (!File.Exists(keyFile)) return null;
            if (!PrivateFile.IsOwnerOnly(keyFile))
                throw new TokenProtectionException(
                    $"The key file {keyFile} may be read by other users; it must be readable by its owner only (0600).");

            text = File.ReadAllText(keyFile);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new TokenProtectionException($"The key file {keyFile} cannot be read: {error.Message}", error);
        }

        return CommandKeySource.ParseKey(text) ??
               throw new TokenProtectionException($"The key file {keyFile} does not hold a key.");
    }
}
