using System.Globalization;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Memory.Store;

namespace AgentsToolkit.Core.Services.Memory.Client;

/// <summary>
///     A server's link to the store that runs on another computer (docs/shared-memory/PLAN.md, decisions 7 and 8): its
///     data folder holds no store, only the address the forward listens on (<c>server_url</c> in <c>config.toml</c>)
///     and the machine's own key in the two files the store's hooks and bridge read (<c>auth-token</c>,
///     <c>auth-header</c>), for the owner alone. Without those the machine is not connected.
/// </summary>
public static partial class MemoryClientLink
{
    private const string TokenFile = "auth-token";
    private const string HeaderFile = "auth-header";

    /// <summary>The address and the key written, in place of what was there.</summary>
    /// <exception cref="IOException">A file cannot be written.</exception>
    public static void Write(MemoryFiles files, int port, string key)
    {
        PrivateFile.WriteAllText(files.ConfigFile,
            string.Create(CultureInfo.InvariantCulture, $"server_url = \"{MemoryHealth.Url(port)}\"\n"));
        PrivateFile.WriteAllText(Path.Combine(files.DataDir, TokenFile), key);
        PrivateFile.WriteAllText(Path.Combine(files.DataDir, HeaderFile), "Authorization: Bearer " + key);
    }

    /// <summary>Another port for the link there is (the key stays); false when the machine holds no key.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public static bool Move(MemoryFiles files, int port)
    {
        if (!File.Exists(Path.Combine(files.DataDir, TokenFile))) return false;

        PrivateFile.WriteAllText(files.ConfigFile,
            string.Create(CultureInfo.InvariantCulture, $"server_url = \"{MemoryHealth.Url(port)}\"\n"));
        return true;
    }

    /// <summary>The key and the address removed; what the hooks queued stays for a later link.</summary>
    public static void Remove(MemoryFiles files)
    {
        foreach (var file in new[] { files.ConfigFile, Path.Combine(files.DataDir, TokenFile), Path.Combine(files.DataDir, HeaderFile) })
            SharedFile.TryDelete(file);
    }

    /// <summary>The port the link's address names; null when the machine is not connected.</summary>
    public static int? Port(MemoryFiles files)
    {
        try
        {
            if (!File.Exists(Path.Combine(files.DataDir, TokenFile)) || !File.Exists(files.ConfigFile)) return null;

            var match = ServerUrl().Match(File.ReadAllText(files.ConfigFile));
            return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture,
                out var port)
                ? port
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [GeneratedRegex("""^server_url\s*=\s*"http://127\.0\.0\.1:(\d{1,5})"\s*$""", RegexOptions.Multiline)]
    private static partial Regex ServerUrl();
}
