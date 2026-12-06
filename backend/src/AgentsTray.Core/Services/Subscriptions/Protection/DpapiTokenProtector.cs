using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>Windows DPAPI, current-user scope: only the same Windows user on the same computer can decrypt.</summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiTokenProtector : ITokenProtector
{
    private static readonly byte[] Entropy = "AgentsTray/token/v1"u8.ToArray();

    public string Protect(string token)
    {
        return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(token), Entropy,
            DataProtectionScope.CurrentUser));
    }

    public string Unprotect(string protectedToken)
    {
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(protectedToken), Entropy,
                DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException error)
        {
            throw new TokenProtectionException("The stored token is not valid base64.", error);
        }
        catch (CryptographicException error)
        {
            throw new TokenProtectionException("The stored token cannot be decrypted by this Windows user.", error);
        }
    }
}