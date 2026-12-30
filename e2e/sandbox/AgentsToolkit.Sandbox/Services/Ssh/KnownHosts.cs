using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Sandbox.Services.Ssh.Models;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Services.Ssh;

/// <summary>
///     ssh's check of a server's host key against known_hosts files: the host as ssh names it there (the address, or
///     <c>[address]:port</c> off port 22), plain or hashed (<c>|1|salt|hash</c>, HMAC-SHA1), comma-separated names; a
///     line with the same key type and another key is a changed key. <c>accept-new</c> appends a line to the first file.
/// </summary>
public static class KnownHosts
{
    /// <summary>How ssh names the host in known_hosts.</summary>
    public static string Pattern(string address, int port)
    {
        return port == 22 ? address : $"[{address}]:{port.ToString(CultureInfo.InvariantCulture)}";
    }

    public static KnownHostCheck Check(IEnumerable<string> files, string address, int port, ScenarioHostKey key)
    {
        var pattern = Pattern(address, port);
        var changed = false;
        foreach (var file in files.Where(File.Exists))
        foreach (var raw in File.ReadAllLines(file))
        {
            var fields = raw.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 3 || fields[0].StartsWith('#') || fields[0].StartsWith('@') || !Names(fields[0], pattern))
                continue;

            if (fields[1] == key.Type && fields[2] == key.Base64) return KnownHostCheck.Known;
            if (fields[1] == key.Type) changed = true;
        }

        return changed ? KnownHostCheck.Changed : KnownHostCheck.Unknown;
    }

    /// <summary>The key added for the host, as <c>accept-new</c> does.</summary>
    public static void Add(string file, string address, int port, ScenarioHostKey key)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.AppendAllText(file, $"{Pattern(address, port)} {key.Type} {key.Base64}\n");
    }

    /// <summary>The key's name as ssh prints it (<c>ED25519</c>).</summary>
    public static string KindOf(ScenarioHostKey key)
    {
        return key.Type switch
        {
            "ssh-ed25519" => "ED25519",
            "ssh-rsa" => "RSA",
            _ when key.Type.StartsWith("ecdsa", StringComparison.Ordinal) => "ECDSA",
            _ => key.Type.ToUpperInvariant()
        };
    }

    private static bool Names(string field, string pattern)
    {
        if (!field.StartsWith("|1|", StringComparison.Ordinal))
            return field.Split(',').Any(name => name == pattern);

        var parts = field.Split('|');
        if (parts.Length != 4) return false;

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var hash = HMACSHA1.HashData(salt, Encoding.ASCII.GetBytes(pattern));
            return Convert.ToBase64String(hash) == parts[3];
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
