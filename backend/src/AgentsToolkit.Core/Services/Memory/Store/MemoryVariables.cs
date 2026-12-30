using System.Security.Cryptography;

namespace AgentsToolkit.Core.Services.Memory.Store;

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

    /// <summary>The secret that lets a holder give the store's root user a new password (<c>POST /auth/recovery</c>).</summary>
    public const string RecoveryToken = "AI_MEMORY_AUTH__RECOVERY_TOKEN";

    private const int RecoveryTokenBytes = 32;

    /// <summary>A folder holding the store's archive for tests and offline use (the hash is checked all the same).</summary>
    public const string ArchivesOverride = "AGENTS_TOOLKIT_MEMORY_ARCHIVES";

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

    /// <summary>
    ///     The same for the store's server. Once the store has a user (a server's key makes one, MemoryKeys) it starts
    ///     only with a root user that can sign in or with a recovery secret. The tray signs nobody in, so it gives a
    ///     secret of its own, new for every start and kept nowhere: the store starts, and nobody can use the recovery.
    /// </summary>
    public static IReadOnlyDictionary<string, string?> ForServer(MemoryFiles files)
    {
        return new Dictionary<string, string?>(For(files))
        {
            [RecoveryToken] = Convert.ToHexString(RandomNumberGenerator.GetBytes(RecoveryTokenBytes))
        };
    }
}
