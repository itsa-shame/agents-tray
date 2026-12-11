using System.Security.Cryptography;
using AgentsTray.Domain.Machines;

namespace AgentsTray.Core.Services.ServerSetup.Archives;

/// <summary>
///     The server part's archives this tray carries (docs/remote-agents/PLAN.md, decision 23): <c>server/</c> beside the
///     backend, or the folder <see cref="Variable" /> names (development and the tests), each
///     <c>agents-tray-server-&lt;version&gt;-linux-&lt;arch&gt;.tar.gz</c> as scripts/package-linux-server.sh writes it.
///     Nothing is downloaded: a tray without the archive cannot set a server up.
/// </summary>
/// <param name="folder">Where the archives are.</param>
/// <param name="version">This tray's version (the part of its build before <c>+</c>).</param>
public sealed class ServerArchives(string folder, string version)
{
    public string Folder { get; } = folder;

    /// <summary>A folder holding the archives instead of <c>server/</c> beside the backend; the product and the tests read it alike.</summary>
    public const string Variable = "AGENTS_TRAY_SERVER_PACKAGES";

    /// <summary>The folder: <see cref="Variable" /> when set, else <c>server/</c> beside the backend.</summary>
    public static string DefaultFolder(string backendFolder)
    {
        return Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } given
            ? given
            : Path.Combine(backendFolder, "server");
    }

    /// <summary>The archive's folder inside it, and its name without <c>.tar.gz</c>.</summary>
    public static string NameOf(string version, ServerArchitecture architecture)
    {
        return $"agents-tray-server-{version}-linux-{Code(architecture)}";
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
