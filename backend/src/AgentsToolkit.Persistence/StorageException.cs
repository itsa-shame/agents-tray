namespace AgentsToolkit.Persistence;

/// <summary>
///     The settings database could not be read or written (locked past the wait, damaged, the disk full). An
///     <see cref="IOException" />, so callers that handle a file that cannot be saved handle this too.
/// </summary>
public sealed class StorageException(string message, Exception? inner) : IOException(message, inner);
