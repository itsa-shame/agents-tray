using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Services.Remote.HostKeys;

/// <summary>
///     Host keys in the line format of known_hosts (and ssh-keyscan): <c>host type base64 [comment]</c>. A key
///     counts only when its blob is an SSH public key of the type its line names (the blob starts with that name), so a
///     garbled or truncated line is never shown for confirmation.
/// </summary>
public static class HostKeyLines
{
    /// <summary>The key types a server may present, by their SSH names.</summary>
    public static readonly IReadOnlySet<string> Types = new HashSet<string>(StringComparer.Ordinal)
    {
        "ssh-ed25519", "ecdsa-sha2-nistp256", "ecdsa-sha2-nistp384", "ecdsa-sha2-nistp521", "ssh-rsa",
        "sk-ssh-ed25519@openssh.com", "sk-ecdsa-sha2-nistp256@openssh.com"
    };

    private const int LengthBytes = 4;

    /// <summary>The keys in the text; comments, blank lines and lines without a valid key are skipped.</summary>
    public static IReadOnlyList<HostKey> Parse(string text)
    {
        var keys = new List<HostKey>();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var fields = line.Split((char[]?)null, 4, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 3 && KeyOf(fields[1], fields[2]) is { } key) keys.Add(key);
        }

        return keys;
    }

    /// <summary>The key when the blob is an SSH public key of <paramref name="type" />; else null.</summary>
    public static HostKey? KeyOf(string type, string base64)
    {
        if (!Types.Contains(type)) return null;

        byte[] blob;
        try
        {
            blob = Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            return null;
        }

        return NamesItsType(blob, type) ? new HostKey(type, base64, Fingerprint(blob)) : null;
    }

    /// <summary>ssh's fingerprint: <c>SHA256:</c> and the blob's SHA-256 in base64 without padding.</summary>
    public static string Fingerprint(byte[] blob)
    {
        return "SHA256:" + Convert.ToBase64String(SHA256.HashData(blob)).TrimEnd('=');
    }

    /// <summary>The blob starts with its type as an SSH string: a 32-bit big-endian length, then that many bytes.</summary>
    private static bool NamesItsType(byte[] blob, string type)
    {
        if (blob.Length < LengthBytes) return false;

        var length = BinaryPrimitives.ReadUInt32BigEndian(blob);
        return length == type.Length && blob.Length > LengthBytes + length &&
               Encoding.ASCII.GetString(blob, LengthBytes, (int)length) == type;
    }
}
