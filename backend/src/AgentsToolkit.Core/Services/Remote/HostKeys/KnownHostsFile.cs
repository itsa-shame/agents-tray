using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Remote.Helpers;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Services.Remote.HostKeys;

/// <summary>
///     The tray's own known hosts (<c>&lt;data&gt;/ssh/known_hosts</c>, read by every ssh it starts before the user's
///     own file, which it never writes): a confirmed key is added in OpenSSH's format, <c>host type base64</c>, where the
///     host is the address, or <c>[address]:port</c> off port 22. A key confirmed for a host replaces what the file held
///     for it (the server was set up again). The user's file is read too, hashed host names included
///     (<c>|1|salt|hash</c>, Debian's and Ubuntu's default), to tell whether a key is trusted already.
/// </summary>
public static class KnownHostsFile
{
    public const int DefaultPort = 22;

    private const string HashedPrefix = "|1|";

    /// <summary>How ssh names the host in known_hosts.</summary>
    public static string HostPattern(string address, int port)
    {
        var bare = SshAddresses.Bare(address);
        return port == DefaultPort ? bare : $"[{bare}]:{port.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <exception cref="IOException">The file cannot be written.</exception>
    public static void Add(string file, string address, int port, HostKey key)
    {
        var pattern = HostPattern(address, port);
        var kept = Lines(file).Where(line => !NamesHost(line, pattern));
        PrivateFile.WriteAllText(file, string.Join('\n', [.. kept, $"{pattern} {key.Type} {key.Base64}"]) + "\n");
    }

    /// <summary>The host's lines taken out of the tray's file (a server forgotten); false when it held none.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public static bool Forget(string file, string address, int port)
    {
        var pattern = HostPattern(address, port);
        var lines = Lines(file).ToList();
        var kept = lines.Where(line => !NamesHost(line, pattern)).ToList();
        if (kept.Count == lines.Count) return false;

        PrivateFile.WriteAllText(file, kept.Count == 0 ? "" : string.Join('\n', kept) + "\n");
        return true;
    }

    /// <summary>Whether the file trusts this key for this host (plain or hashed host names).</summary>
    public static bool Holds(string file, string address, int port, HostKey key)
    {
        var pattern = HostPattern(address, port);
        return Lines(file).Any(line => NamesHost(line, pattern) &&
                                       line.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [_, var type, var blob, ..] &&
                                       type == key.Type && blob == key.Base64);
    }

    private static IEnumerable<string> Lines(string file)
    {
        return File.Exists(file)
            ? SharedFile.ReadAllText(file).Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0)
            : [];
    }

    /// <summary>A key line whose host names (comma-separated, the first field) include <paramref name="pattern" />.</summary>
    private static bool NamesHost(string line, string pattern)
    {
        if (line.StartsWith('#') || line.StartsWith('@')) return false;

        var names = line.Split(' ', 2)[0];
        return names.Split(',').Any(name => name == pattern || HashMatches(name, pattern));
    }

    /// <summary>A hashed name: <c>|1|</c>, the salt and HMAC-SHA1(salt, host), both base64.</summary>
    private static bool HashMatches(string name, string pattern)
    {
        if (!name.StartsWith(HashedPrefix, StringComparison.Ordinal)) return false;

        var parts = name[HashedPrefix.Length..].Split('|');
        if (parts.Length != 2) return false;

        try
        {
            var hash = HMACSHA1.HashData(Convert.FromBase64String(parts[0]), Encoding.ASCII.GetBytes(pattern));
            return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(parts[1]));
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
