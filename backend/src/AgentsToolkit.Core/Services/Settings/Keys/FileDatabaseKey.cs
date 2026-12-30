using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.Settings.Keys;

/// <summary>
///     The key in a file only its owner may read (0600): a server, a Linux without a key ring, a test's folder. A copy of
///     the whole data folder holds the key too. A file others may read is refused, as ssh refuses such a key.
/// </summary>
public sealed class FileDatabaseKey(string file) : IDatabaseKey
{
    public string? Existing()
    {
        return File.Exists(file) && PrivateFile.IsOwnerOnly(file) ? KeyText.Parse(File.ReadAllText(file)) : null;
    }

    public string GetOrCreate()
    {
        if (!File.Exists(file)) PrivateFile.CreateNew(file, KeyText.New());
        return Existing() ?? throw new IOException($"The key file {file} holds no key, or other users may read it.");
    }
}
