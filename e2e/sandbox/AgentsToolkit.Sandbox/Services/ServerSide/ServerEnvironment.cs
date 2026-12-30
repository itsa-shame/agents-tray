using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Storage.Servers;

namespace AgentsToolkit.Sandbox.Services.ServerSide;

/// <summary>
///     The environment of a process on a fake server, as sshd gives the service user's command: the fake home, the
///     server's own sandbox file (so its agents never count as this computer's, and a test build of the backend reads the
///     server's machine), its PATH (<c>~/.local/bin</c>, the server's programs, the system's), its temp folder, the SSH
///     variables (the Antigravity CLI keeps a file token under SSH_CONNECTION), the hub; nothing of this computer's
///     askpass, Mutagen or git settings.
/// </summary>
public static class ServerEnvironment
{
    /// <summary>The variables of this computer's side that never reach a server.</summary>
    private static readonly string[] LocalOnly =
    [
        "SSH_ASKPASS", "SSH_ASKPASS_REQUIRE", "AGENTS_TOOLKIT_ASKPASS", "AGENTS_TOOLKIT_INSTANCE", "AGENTS_TOOLKIT_SSH",
        "AGENTS_TOOLKIT_SSH_CONFIG", "GIT_SSH", "GIT_SSH_VARIANT", "GIT_SSH_COMMAND", "GIT_TERMINAL_PROMPT",
        "MUTAGEN_DATA_DIRECTORY", "MUTAGEN_SSH_PATH", "MUTAGEN_DISABLE_AUTOSTART", "MUTAGEN_SSH_CONNECT_TIMEOUT",
        "XDG_DATA_HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME", "XDG_RUNTIME_DIR", "AGENTS_TOOLKIT_SERVER_PACKAGES",
        "AGENTS_TOOLKIT_MUTAGEN_ARCHIVES", "DISPLAY", "WAYLAND_DISPLAY", "DBUS_SESSION_BUS_ADDRESS"
    ];

    /// <param name="terminal">ssh asked for a terminal: <c>TERM</c> is set as a terminal's.</param>
    public static IReadOnlyDictionary<string, string?> For(FakeServer server, string address, int port, bool terminal)
    {
        var variables = Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .ToDictionary(name => name, name => (string?)Environment.GetEnvironmentVariable(name), StringComparer.Ordinal);
        foreach (var name in LocalOnly) variables.Remove(name);

        var home = server.Home;
        var temp = Path.Combine(server.Root, "tmp");
        Directory.CreateDirectory(temp);
        variables["HOME"] = home;
        variables[Machine.SandboxVariable] = EnsureSandboxFile(server);
        variables[FakeServer.Variable] = server.Root;
        variables["USER"] = variables["LOGNAME"] = Storage.Servers.ServerScenario.ServiceUser;
        variables["SHELL"] = "/bin/bash";
        variables["LANG"] = "C.UTF-8";
        variables["TMPDIR"] = variables["TEMP"] = variables["TMP"] = temp;
        variables["SSH_CONNECTION"] = $"203.0.113.1 50022 {address} {port}";
        variables["SSH_CLIENT"] = $"203.0.113.1 50022 {port}";
        variables["TERM"] = terminal ? "xterm-256color" : null;
        if (OperatingSystem.IsWindows())
        {
            variables["USERPROFILE"] = home;
            variables["LOCALAPPDATA"] = Path.Combine(home, "AppData", "Local");
            variables["APPDATA"] = Path.Combine(home, "AppData", "Roaming");
        }

        var system = OperatingSystem.IsWindows()
            ? (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Where(folder =>
                folder.StartsWith(Environment.GetEnvironmentVariable("SystemRoot") ?? "C:\\Windows", StringComparison.OrdinalIgnoreCase))
            : ["/usr/bin", "/bin", "/usr/sbin", "/sbin"];
        variables["PATH"] = string.Join(Path.PathSeparator,
            [Path.Combine(home, ".local", "bin"), server.Bin, .. system]);
        return variables;
    }

    /// <summary>
    ///     The server side's sandbox file (written once): the fake home as every known folder's root, the server's own
    ///     system root, the hub for every HTTPS call, nothing else reachable.
    /// </summary>
    public static string EnsureSandboxFile(FakeServer server)
    {
        if (File.Exists(server.SandboxFile)) return server.SandboxFile;

        var home = server.Home;
        Directory.CreateDirectory(home);
        Directory.CreateDirectory(Path.Combine(server.Root, "system"));
        var hub = Environment.GetEnvironmentVariable("AGENTS_TOOLKIT_HUB");
        var file = new JsonObject
        {
            ["home"] = home,
            ["localAppData"] = Path.Combine(home, "AppData", "Local"),
            ["appData"] = Path.Combine(home, "AppData", "Roaming"),
            ["programFiles"] = Path.Combine(server.Root, "programs"),
            ["systemRoot"] = Path.Combine(server.Root, "system"),
            ["urls"] = hub is { Length: > 0 } ? new JsonObject { ["https://"] = hub.TrimEnd('/') + "/net/" } : new JsonObject(),
            ["blockOtherUrls"] = true
        };
        SharedFile.WriteAllTextAtomic(server.SandboxFile, file.ToJsonString());
        return server.SandboxFile;
    }
}
