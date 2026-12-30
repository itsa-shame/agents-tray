namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Where Mutagen lives in the tray's data folder (<c>&lt;data&gt;/mutagen</c>): its build in a folder of its version,
///     its own data folder (the daemon and its sessions; never <c>~/.mutagen</c>), the download in progress, and the ssh
///     shim on macOS and Linux.
/// </summary>
/// <param name="Root"><see cref="Paths.AppPaths.MutagenDir" />.</param>
public sealed record MutagenFiles(string Root, MutagenArchive Archive)
{
    public string InstallDir => Path.Combine(Root, MutagenRelease.Version);

    public string Executable => Path.Combine(InstallDir, Archive.Executable);

    /// <summary>The agents of every platform, beside the CLI, where the CLI looks for them.</summary>
    public string AgentBundle => Path.Combine(InstallDir, AgentBundleName);

    /// <summary>Written last by an install, holding the archive's SHA-256: an install cut short is not taken for one.</summary>
    public string Marker => Path.Combine(InstallDir, "installed");

    /// <summary><c>MUTAGEN_DATA_DIRECTORY</c>: the daemon's lock and channel, the sessions.</summary>
    public string DataDir => Path.Combine(Root, "data");

    public string StagingDir => Path.Combine(Root, "staging");

    /// <summary>The download so far: a later try goes on from its end.</summary>
    public string PartFile => Path.Combine(StagingDir, Archive.FileName + ".part");

    /// <summary>The ssh shim's folder on macOS and Linux (on Windows the CLI's <c>mutagen-ssh</c> folder).</summary>
    public string UnixShimDir => Path.Combine(Root, "ssh");

    public const string AgentBundleName = "mutagen-agents.tar.gz";

    /// <summary>The pinned build is unpacked here, whole.</summary>
    public bool IsInstalled()
    {
        try
        {
            return File.Exists(Executable) && File.Exists(AgentBundle) && File.Exists(Marker) &&
                   File.ReadAllText(Marker).Trim() == Archive.Sha256;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
