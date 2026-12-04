using System.Security.Cryptography;
using System.Text;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>
///     AES-256-GCM with a key the operating system keeps for the user (macOS Keychain, Linux Secret
///     Service). The stored form is "v1:" + base64(nonce | tag | ciphertext); the key never touches disk.
/// </summary>
public sealed class AesGcmTokenProtector(IKeySource keys) : ITokenProtector
{
    private const string Prefix = "v1:";
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private static readonly byte[] AssociatedData = "AgentsTray/token/v1"u8.ToArray();

    public string Protect(string token)
    {
        var plain = Encoding.UTF8.GetBytes(token);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var sealedBytes = new byte[NonceSize + TagSize + plain.Length];
        using (var aes = new AesGcm(keys.GetOrCreateKey(), TagSize))
        {
            aes.Encrypt(nonce, plain, sealedBytes.AsSpan(NonceSize + TagSize), sealedBytes.AsSpan(NonceSize, TagSize),
                AssociatedData);
        }

        nonce.CopyTo(sealedBytes, 0);
        return Prefix + Convert.ToBase64String(sealedBytes);
    }

    public string Unprotect(string protectedToken)
    {
        if (!protectedToken.StartsWith(Prefix, StringComparison.Ordinal))
            throw new TokenProtectionException(
                "The stored token was protected another way (another operating system?).");

        byte[] sealedBytes;
        try
        {
            sealedBytes = Convert.FromBase64String(protectedToken[Prefix.Length..]);
        }
        catch (FormatException error)
        {
            throw new TokenProtectionException("The stored token is not valid base64.", error);
        }

        if (sealedBytes.Length < NonceSize + TagSize)
            throw new TokenProtectionException("The stored token is too short.");

        var plain = new byte[sealedBytes.Length - NonceSize - TagSize];
        try
        {
            using var aes = new AesGcm(keys.GetExistingKey(), TagSize);
            aes.Decrypt(sealedBytes.AsSpan(0, NonceSize), sealedBytes.AsSpan(NonceSize + TagSize),
                sealedBytes.AsSpan(NonceSize, TagSize), plain, AssociatedData);
        }
        catch (CryptographicException error)
        {
            throw new TokenProtectionException("The stored token cannot be decrypted with this user's key.", error);
        }

        return Encoding.UTF8.GetString(plain);
    }
}