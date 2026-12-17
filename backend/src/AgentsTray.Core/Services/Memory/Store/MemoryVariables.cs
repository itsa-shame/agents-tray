namespace AgentsTray.Core.Services.Memory.Store;

/// <summary>
///     The environment the tray gives the store's program: its data folder and the folder it takes for the home folder,
///     and none of the variables that would point it at another store.
/// </summary>
public static class MemoryVariables
{
    public const string DataDir = "AI_MEMORY_DATA_DIR";

    /// <summary>What the store takes for the user's home folder (its agent detection and its home marker look there).</summary>
    public const string Home = "AI_MEMORY_HOME";

    public const string ServerUrl = "AI_MEMORY_SERVER_URL";

    public const string AuthToken = "AI_MEMORY_AUTH_TOKEN";

    /// <summary>A folder holding the store's archive for tests and offline use (the hash is checked all the same).</summary>
    public const string ArchivesOverride = "AGENTS_TRAY_MEMORY_ARCHIVES";

    public static IReadOnlyDictionary<string, string?> For(MemoryFiles files)
    {
        return new Dictionary<string, string?>
        {
            [DataDir] = files.DataDir,
            [Home] = files.HomeDir,
            [ServerUrl] = null,
            [AuthToken] = null
        };
    }
}
