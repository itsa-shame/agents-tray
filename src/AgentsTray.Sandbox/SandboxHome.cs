namespace AgentsTray.Sandbox;

/// <summary>
///     Where an emulator may write: only inside a test sandbox (AGENTS_TRAY_SANDBOX set by the harness and inherited from
///     the app), and only under the home the sandbox's environment gives (USERPROFILE on Windows, as Node's
///     os.homedir() reads it; HOME elsewhere), never the known folders, which would be the real user's.
/// </summary>
public static class SandboxHome
{
    public const string SandboxVariable = "AGENTS_TRAY_SANDBOX";
    public const int OutsideSandbox = 65;

    /// <summary>The sandbox's home, or null (with the reason on stderr) when this does not run in a sandbox.</summary>
    public static string? Home()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(SandboxVariable)))
        {
            Console.Error.WriteLine($"sandbox-emulator: {SandboxVariable} is not set; emulators run only in a test sandbox.");
            return null;
        }

        var home = Environment.GetEnvironmentVariable(OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME");
        if (string.IsNullOrEmpty(home) || !Path.IsPathFullyQualified(home))
        {
            Console.Error.WriteLine("sandbox-emulator: the sandbox gives no home folder.");
            return null;
        }

        return home;
    }

    /// <summary>
    ///     A file of the sandbox's machine outside the user's home (a key store), next to the sandbox file; null (the reason
    ///     on stderr) outside a sandbox.
    /// </summary>
    public static string? MachineFile(string name)
    {
        var sandboxFile = Environment.GetEnvironmentVariable(SandboxVariable);
        if (string.IsNullOrEmpty(sandboxFile) || !Path.IsPathFullyQualified(sandboxFile))
        {
            Console.Error.WriteLine($"sandbox-emulator: {SandboxVariable} names no sandbox file.");
            return null;
        }

        return Path.Combine(Path.GetDirectoryName(sandboxFile)!, name);
    }
}
