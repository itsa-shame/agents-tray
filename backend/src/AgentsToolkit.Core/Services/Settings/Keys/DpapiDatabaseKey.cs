using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.Settings.Keys;

/// <summary>Windows: the key in a file DPAPI encrypts for this user on this machine; elsewhere the file opens nothing.</summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiDatabaseKey(string file) : IDatabaseKey
{
    public string? Existing()
    {
        if (!File.Exists(file)) return null;

        try
        {
            var kept = Convert.FromBase64String(File.ReadAllText(file));
            return KeyText.Parse(Encoding.ASCII.GetString(ProtectedData.Unprotect(kept, null, DataProtectionScope.CurrentUser)));
        }
        catch (Exception error) when (error is FormatException or CryptographicException)
        {
            return null;
        }
    }

    public string GetOrCreate()
    {
        if (!File.Exists(file))
        {
            var kept = ProtectedData.Protect(Encoding.ASCII.GetBytes(KeyText.New()), null, DataProtectionScope.CurrentUser);
            PrivateFile.CreateNew(file, Convert.ToBase64String(kept));
        }

        return Existing() ?? throw new IOException($"Windows does not open the key file {file} for this user.");
    }
}
