using Microsoft.Extensions.Logging;
using Traika.Sandbox.Services.Ssh;
using Traika.Sandbox.Storage.Servers;

namespace Traika.Sandbox.Services.Mutagen;

/// <summary>
///     The fake server a session's beta names (<c>traika-&lt;id&gt;:&lt;path&gt;</c>), found the way Mutagen's ssh
///     would reach it: the host through the tray's SSH configuration (<c>TRAIKA_SSH_CONFIG</c>, which the tray gives
///     Mutagen for its shim), then the sandbox's server at that address and port. The stand-in does not run ssh itself:
///     its daemon copies files on this disk, and the scenario says whether the server can be reached.
/// </summary>
public static class SyncServers
{
    public const string ConfigVariable = "TRAIKA_SSH_CONFIG";

    public static FakeServer? Resolve(string host, ILogger logger)
    {
        var home = Environment.GetEnvironmentVariable(OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME") ?? "";
        var config = SshConfigFile.For(Environment.GetEnvironmentVariable(ConfigVariable), host, home);
        var address = config.TryGetValue("hostname", out var names) && names.Count > 0 ? names[0] : host;
        var port = config.TryGetValue("port", out var ports) && ports.Count > 0 ? int.Parse(ports[0], System.Globalization.CultureInfo.InvariantCulture) : 22;
        return FakeServers.FolderOf(logger) is { } folder ? FakeServers.Find(folder, address, port) : null;
    }
}
