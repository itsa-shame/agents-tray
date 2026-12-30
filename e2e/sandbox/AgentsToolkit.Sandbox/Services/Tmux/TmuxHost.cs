using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Storage.Servers;

namespace AgentsToolkit.Sandbox.Services.Tmux;

/// <summary>
///     The tmux stand-in on a fake server: this emulator copied as <c>tmux</c> into the server's programs
///     (<see cref="FakeServer.Bin" />, on its PATH, as setup's packages step puts tmux there), which also hosts each
///     session (<see cref="TmuxSessionHost" />).
/// </summary>
public static class TmuxHost
{
    public static string Executable(FakeServer server)
    {
        var file = Path.Combine(server.Bin, OperatingSystem.IsWindows() ? "tmux.exe" : "tmux");
        if (!File.Exists(file))
        {
            var self = Environment.ProcessPath ?? throw new InvalidOperationException("No executable to copy.");
            ExecutableFile.Replace(self, file);
        }

        return file;
    }
}
