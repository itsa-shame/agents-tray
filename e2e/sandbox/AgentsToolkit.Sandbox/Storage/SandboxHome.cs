using AgentsToolkit.Core.Platform;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Storage;

/// <summary>
///     Where an emulator may write: only inside a test sandbox (<see cref="Machine.SandboxVariable" /> set by the harness
///     and inherited from the app), and only under the home the sandbox's environment gives (USERPROFILE on Windows, as
///     Node's os.homedir() reads it; HOME elsewhere), never the known folders, which would be the real user's.
/// </summary>
public static class SandboxHome
{
    /// <summary>The sandbox's home, or null (the reason on stderr) when this does not run in a sandbox.</summary>
    public static string? Home(ILogger logger)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Machine.SandboxVariable)))
        {
            logger.LogError("sandbox-emulator: {Variable} is not set; emulators run only in a test sandbox.",
                Machine.SandboxVariable);
            return null;
        }

        var home = Environment.GetEnvironmentVariable(Host.Current == HostOs.Windows ? "USERPROFILE" : "HOME");
        if (string.IsNullOrEmpty(home) || !Path.IsPathFullyQualified(home))
        {
            logger.LogError("sandbox-emulator: the sandbox gives no home folder.");
            return null;
        }

        return home;
    }

    /// <summary>
    ///     A file of the sandbox's machine outside the user's home (a key store), next to the sandbox file; null (the reason
    ///     on stderr) outside a sandbox.
    /// </summary>
    public static string? MachineFile(string name, ILogger logger)
    {
        var sandboxFile = Environment.GetEnvironmentVariable(Machine.SandboxVariable);
        if (string.IsNullOrEmpty(sandboxFile) || !Path.IsPathFullyQualified(sandboxFile))
        {
            logger.LogError("sandbox-emulator: {Variable} names no sandbox file.", Machine.SandboxVariable);
            return null;
        }

        return Path.Combine(Path.GetDirectoryName(sandboxFile)!, name);
    }
}
