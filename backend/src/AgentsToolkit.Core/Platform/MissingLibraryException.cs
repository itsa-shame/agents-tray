namespace AgentsToolkit.Core.Platform;

/// <summary>
///     A part refused because a system library it needs is missing here (OpenSSL on a server): what would have aborted
///     the process is a failure with a message instead. The backend answers it as unsupported.
/// </summary>
public sealed class MissingLibraryException(string message) : Exception(message);
