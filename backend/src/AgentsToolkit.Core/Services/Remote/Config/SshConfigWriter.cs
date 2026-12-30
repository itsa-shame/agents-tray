using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Models;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Services.Remote.Config;

/// <summary>
///     Keeps the tray's SSH configuration file (<see cref="AppPaths.SshConfigFile" />, 0600 in a 0700 folder) in step
///     with the servers: written when its text would change, left alone otherwise. The user's own SSH files are never
///     written.
/// </summary>
public sealed class SshConfigWriter(AppPaths paths, SshUserFiles user, HostOs os)
{
    public string File => paths.SshConfigFile;

    private readonly Lock _gate = new();
    private string? _written;

    /// <summary>True when the file was written, false when it already held this text.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder belongs to someone else.</exception>
    public bool Write(IEnumerable<ServerMachine> servers)
    {
        var text = SshConfigText.Of(servers, paths.KnownHostsFile, user, os);
        lock (_gate)
        {
            // What this process wrote last, as long as the file is still there; else what the file holds.
            var stored = _written is not null && System.IO.File.Exists(File) ? _written : Stored();
            _written = stored;
            if (text == stored) return false;

            PrivateFile.WriteAllText(File, text);
            _written = text;
            return true;
        }
    }

    /// <summary>What the file holds now; null when there is none.</summary>
    private string? Stored()
    {
        return System.IO.File.Exists(File) ? SharedFile.ReadAllText(File) : null;
    }
}
