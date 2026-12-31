using Traika.Core.Platform;

namespace Traika.Core.Services.Launch.Models;

/// <summary>
///     The tray's CLI (<c>traika-cli</c>): its path and the OS that runs it. Terminals run it to start an agent or a
///     tool window (switch, install, uninstall); the agents' status lines call it.
/// </summary>
public sealed record TrayCli(HostOs Os, string Path)
{
    public bool Exists => File.Exists(Path);
}