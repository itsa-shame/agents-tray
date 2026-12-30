using System.Security.Cryptography;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Archives;

/// <summary>
///     The server part's archives this tray carries (docs/remote-agents/PLAN.md, decision 23): <c>server/</c> beside the
///     backend (in the macOS bundle <c>Contents/Resources/server</c>), or the folder <see cref="Variable" /> names
///     (development and the tests), each <c>agents-toolkit-server-&lt;version&gt;-linux-&lt;arch&gt;.tar.gz</c> as
///     scripts/package-linux-server.sh writes it. Nothing is downloaded: a tray without the archive cannot set a server up.
/// </summary>
/// <param name="folder">Where the archives are.</param>
/// <param name="version">This tray's version (the part of its build before <c>+</c>).</param>
public sealed class ServerArchives(string folder, string version)
{
    public string Folder { get; } = folder;

    /// <summary>A folder holding the archives instead of <c>server/</c> beside the backend; the product and the tests read it alike.</summary>
    public const string Variable = "AGENTS_TOOLKIT_SERVER_PACKAGES";

    /// <summary>The folder: <see cref="Variable" /> when set, else the package's (<see cref="FolderFor" />).</summary>
    public static string DefaultFolder(string backendFolder)
    {
        return FolderFor(backendFolder, Environment.GetEnvironmentVariable(Variable));
    }

    /// <summary>
    ///     The folder: <paramref name="given" /> when set; else <c>server/</c> beside the backend (the Windows and Linux
    ///     packages); else, when only that exists, <c>Contents/Resources/server</c> of the macOS bundle, whose backend runs
    ///     from <c>Contents/Helpers</c> (a data file among the helpers would carry its signature in extended attributes,
    ///     which an archive may drop; Resources is sealed by the bundle's own). Neither: <c>server/</c> beside the backend,
    ///     so a build without the archives (a Debug run) names that place when it fails.
    /// </summary>
    public static string FolderFor(string backendFolder, string? given)
    {
        if (given is { Length: > 0 }) return given;

        var beside = Path.Combine(backendFolder, "server");
        var bundled = Path.GetFullPath(Path.Combine(backendFolder, "..", "Resources", "server"));
        return !Directory.Exists(beside) && Directory.Exists(bundled) ? bundled : beside;
    }

    /// <summary>The archive's folder inside it, and its name without <c>.tar.gz</c>.</summary>
    public static string NameOf(string version, ServerArchitecture architecture)
    {
        return $"agents-toolkit-server-{version}-linux-{Code(architecture)}";
    }

    public static string Code(ServerArchitecture architecture)
    {
        return architecture == ServerArchitecture.Arm64 ? "arm64" : "x64";
    }

    /// <summary>The archive for the architecture; null when this tray carries none.</summary>
    public ServerArchive? Find(ServerArchitecture architecture)
    {
        var name = NameOf(version, architecture);
        var file = new FileInfo(Path.Combine(Folder, name + ".tar.gz"));
        return file.Exists ? new ServerArchive(file.FullName, name, file.Length) : null;
    }

    /// <summary>The file's SHA-256 in lower-case hex, read whole.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    public static string Sha256Of(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
