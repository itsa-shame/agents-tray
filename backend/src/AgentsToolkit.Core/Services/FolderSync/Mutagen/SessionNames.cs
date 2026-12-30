using System.Security.Cryptography;
using System.Text;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     What ties a Mutagen session to its folder mapping: its name, made from the machine and the local folder (a letter
///     first, letters, digits and dashes, as Mutagen requires), and two labels a person can read in <c>mutagen sync
///     list</c>. Every session in the tray's own data folder is the tray's: one whose name no mapping has is ended.
/// </summary>
public static class SessionNames
{
    public const string MachineLabel = "agents-tray-machine";

    public const string CopyLabel = "agents-tray-copy";

    private const string Prefix = "at-";

    /// <summary>The session of a mapping: <c>at-</c> and 16 hex digits of the SHA-256 of machine and folder.</summary>
    public static string For(string machineId, string localFolder)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(machineId + "\n" + localFolder));
        return Prefix + Convert.ToHexStringLower(hash)[..16];
    }

    /// <summary>The labels of a mapping's session (each value 63 characters at most, as Mutagen's labels take).</summary>
    public static IReadOnlyDictionary<string, string> Labels(string machineId, string copyName)
    {
        return new Dictionary<string, string>
        {
            [MachineLabel] = Cut(machineId),
            [CopyLabel] = Cut(copyName)
        };
    }

    private static string Cut(string value)
    {
        var cut = value.Length <= 63 ? value : value[..63];
        return cut.Trim('-', '_', '.');
    }
}
