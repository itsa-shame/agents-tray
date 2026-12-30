using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     Where a local folder's copy lives on a server (docs/remote-agents/PLAN.md, Server layout): the service user's
///     <c>~/projects/&lt;name&gt;-&lt;id&gt;</c>. The name is the folder's own, made a slug; a new mapping's id is random
///     (<see cref="NewName" />), so a folder mapped again gets a new copy and an earlier mapping's session, should one be
///     left, meets no copy it knows (Mutagen halts on a missing root). <see cref="NameFor" /> is the id of the local
///     folder's path, which mappings made before had.
/// </summary>
public static partial class ServerFolders
{
    /// <summary>The folder of the copies under the service user's home.</summary>
    public const string ProjectsFolder = "projects";

    /// <summary>The longest slug of the folder's own name.</summary>
    private const int MaxSlugLength = 40;

    private const string Fallback = "folder";

    /// <summary>The copy's folder name for the local folder <paramref name="localFolder" /> (a full path).</summary>
    /// <param name="ignoreCase">The local file system ignores case (Windows, macOS): the id is made from the lower case.</param>
    public static string NameFor(string localFolder, bool ignoreCase)
    {
        var trimmed = localFolder.TrimEnd('\\', '/');
        var own = trimmed[(trimmed.LastIndexOfAny(['\\', '/']) + 1)..];
        var slug = Ids.UniqueSlug(own, Fallback, MaxSlugLength, []);
        var key = ignoreCase ? trimmed.ToLowerInvariant() : trimmed;
        return slug + "-" + Fnv1A(key).ToString("x8", CultureInfo.InvariantCulture);
    }

    /// <summary>A new mapping's copy: the folder's own name as a slug and 8 random hex digits.</summary>
    public static string NewName(string localFolder)
    {
        var trimmed = localFolder.TrimEnd('\\', '/');
        var own = trimmed[(trimmed.LastIndexOfAny(['\\', '/']) + 1)..];
        var slug = Ids.UniqueSlug(own, Fallback, MaxSlugLength, []);
        return slug + "-" + Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4));
    }

    /// <summary>A copy's folder name as <see cref="NameFor" /> or <see cref="NewName" /> makes it: what a server accepts to create.</summary>
    public static bool IsName([NotNullWhen(true)] string? name)
    {
        return name is not null && NamePattern().IsMatch(name);
    }

    /// <summary>FNV-1a over the UTF-8 bytes: stable across runs and machines, and needs no cryptography library.</summary>
    private static uint Fnv1A(string text)
    {
        var hash = 2166136261u;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            hash ^= b;
            hash *= 16777619u;
        }

        return hash;
    }

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,40}-[0-9a-f]{8}\z")]
    private static partial Regex NamePattern();
}
