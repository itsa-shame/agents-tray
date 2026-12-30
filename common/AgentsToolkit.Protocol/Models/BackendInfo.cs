namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     What a client learns about the backend once: the data folder it keeps (shown in the settings, opened from them),
///     and whether its changes are saved (false when the settings database could not be read, or for made-up data).
/// </summary>
public sealed record BackendInfo(string DataDir, bool SavesChanges);
