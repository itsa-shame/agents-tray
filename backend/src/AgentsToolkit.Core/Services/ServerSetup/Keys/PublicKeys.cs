using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Keys;

/// <summary>
///     The user's public keys (<c>~/.ssh/*.pub</c>, or the folder a test names), one of which setup authorizes for the
///     service user (docs/remote-agents/PLAN.md, Setting a machine up, step 1). Read only: the tray never writes the
///     user's SSH files, and a new pair comes from <see cref="KeyMaker" /> under a name no file has.
/// </summary>
/// <param name="folder">The folder of the user's keys.</param>
public sealed class PublicKeys(string folder)
{
    public string Folder { get; } = folder;

    /// <summary>A public key file is small; anything larger is not one.</summary>
    private const long MaxFileBytes = 16 * 1024;

    /// <summary>Each <c>.pub</c> file whose first key line reads, by name.</summary>
    public IReadOnlyList<PublicKeyFile> List()
    {
        if (!Directory.Exists(Folder)) return [];

        return Directory.EnumerateFiles(Folder, "*.pub")
            .Order(StringComparer.Ordinal)
            .Select(Read)
            .OfType<PublicKeyFile>()
            .ToList();
    }

    /// <summary>The key in a <c>.pub</c> file; null when it holds none.</summary>
    public static PublicKeyFile? Read(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length > MaxFileBytes) return null;

            return Parse(path, SharedFile.ReadAllText(path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The line authorized_keys gets for it: type, blob and the comment.</summary>
    /// <exception cref="ArgumentException">The file holds no key.</exception>
    public static string LineOf(string path)
    {
        var line = SharedFile.ReadAllText(path).Split('\n').Select(text => text.Trim())
            .FirstOrDefault(text => text.Length > 0 && !text.StartsWith('#'));
        return line is not null && KeyLine(line) is { } key
            ? key.Line
            : throw new ArgumentException($"{path} holds no public key.", nameof(path));
    }

    private static PublicKeyFile? Parse(string path, string text)
    {
        var line = text.Split('\n').Select(item => item.Trim()).FirstOrDefault(item => item.Length > 0 && !item.StartsWith('#'));
        if (line is null || KeyLine(line) is not { } key) return null;

        var identity = path[..^".pub".Length];
        return new PublicKeyFile(Path.GetFullPath(path), key.Type, key.Fingerprint)
        {
            Comment = key.Comment,
            IdentityFile = File.Exists(identity) ? Path.GetFullPath(identity) : null
        };
    }

    /// <summary>A key line: a known type, a blob of that type, an optional comment without control characters.</summary>
    private static ParsedKey? KeyLine(string line)
    {
        var fields = line.Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 2 || HostKeyLines.KeyOf(fields[0], fields[1]) is not { } key) return null;

        var comment = fields.Length == 3 ? fields[2].Trim() : null;
        if (comment is not null && (comment.Length > 200 || comment.Any(char.IsControl))) comment = null;
        return new ParsedKey(key.Type, key.Base64, key.Fingerprint, comment);
    }

    private sealed record ParsedKey(string Type, string Base64, string Fingerprint, string? Comment)
    {
        public string Line => Comment is null ? $"{Type} {Base64}" : $"{Type} {Base64} {Comment}";
    }
}
