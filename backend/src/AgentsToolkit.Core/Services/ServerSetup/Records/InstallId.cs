using System.Security.Cryptography;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.ServerSetup.Records;

/// <summary>
///     This tray install's id (<c>&lt;data&gt;/install-id</c>): 128 random bits in hex, written once, the owner every
///     install record on a server names (docs/remote-agents/PLAN.md, decision 20). It names no machine or person.
/// </summary>
/// <param name="file">The id's file.</param>
public sealed partial class InstallId(string file, ILogger logger)
{
    private readonly Lock _gate = new();
    private string? _value;

    /// <summary>The id: read from its file, made when there is none (or what is there is not an id).</summary>
    /// <exception cref="IOException">The file cannot be read or written.</exception>
    public string Value
    {
        get
        {
            lock (_gate)
            {
                return _value ??= Load();
            }
        }
    }

    public static bool IsId(string? text)
    {
        return text is not null && IdPattern().IsMatch(text);
    }

    private string Load()
    {
        if (Read() is { } existing) return existing;

        var made = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        if (File.Exists(file))
        {
            // Not an id (a damaged file): the servers set up with the old one count as another install's from now on.
            logger.LogWarning("setup: {File} holds no install id; writing a new one", file);
            PrivateFile.WriteAllText(file, made + "\n");
            return made;
        }

        return PrivateFile.CreateNew(file, made + "\n") ? made : Read() ?? throw new IOException($"{file} holds no install id.");
    }

    private string? Read()
    {
        if (!File.Exists(file)) return null;

        var text = SharedFile.ReadAllText(file).Trim();
        return IsId(text) ? text : null;
    }

    [GeneratedRegex(@"\A[0-9a-f]{32}\z")]
    private static partial Regex IdPattern();
}
