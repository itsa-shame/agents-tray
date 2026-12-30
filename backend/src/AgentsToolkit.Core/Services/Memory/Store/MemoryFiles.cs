namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     Where the shared memory's store lives in the tray's data folder (<c>&lt;data&gt;/memory</c>): its build in a folder
///     of its version, its own data folder (the pages, the index, the token; never the store's default folder in the
///     profile), the folder it takes for the user's home (so it finds and wires no agent by itself), and the download in
///     progress.
/// </summary>
/// <param name="Root"><see cref="Paths.AppPaths.MemoryDir" />.</param>
public sealed record MemoryFiles(string Root, MemoryArchive Archive)
{
    public string InstallDir => Path.Combine(Root, MemoryRelease.Version);

    public string Executable => Path.Combine(InstallDir, Archive.Executable);

    /// <summary>Written last by an install, holding the archive's SHA-256: an install cut short is not taken for one.</summary>
    public string Marker => Path.Combine(InstallDir, "installed");

    /// <summary><c>--data-dir</c>: the wiki, the index, the configuration, the token.</summary>
    public string DataDir => Path.Combine(Root, "data");

    /// <summary>The store's configuration, written by its <c>init</c> and kept by the tray (<see cref="MemoryConfigFile" />).</summary>
    public string ConfigFile => Path.Combine(DataDir, "config.toml");

    /// <summary><c>AI_MEMORY_HOME</c>: an empty folder the store takes for the home folder.</summary>
    public string HomeDir => Path.Combine(Root, "home");

    public string StagingDir => Path.Combine(Root, "staging");

    /// <summary>The download so far: a later try goes on from its end.</summary>
    public string PartFile => Path.Combine(StagingDir, Archive.FileName + ".part");

    /// <summary>The pinned build is unpacked here, whole.</summary>
    public bool IsInstalled()
    {
        try
        {
            return File.Exists(Executable) && File.Exists(Marker) &&
                   File.ReadAllText(Marker).Trim() == Archive.Sha256;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
