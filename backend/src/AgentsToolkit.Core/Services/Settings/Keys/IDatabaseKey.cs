namespace AgentsToolkit.Core.Services.Settings.Keys;

/// <summary>
///     The 256-bit key of the settings database, 64 hex digits, kept where only this user gets it. It protects a copy of
///     the file (a backup, a lost disk, another account), not from programs that run as the user.
/// </summary>
public interface IDatabaseKey
{
    /// <summary>The key; null when there is none, or its store does not give it now (a locked key ring).</summary>
    string? Existing();

    /// <summary>The key, made and kept when there is none yet. Only for a database that is not there yet.</summary>
    /// <exception cref="IOException">It could not be kept.</exception>
    /// <exception cref="UnauthorizedAccessException">The data folder is not writable.</exception>
    string GetOrCreate();
}
