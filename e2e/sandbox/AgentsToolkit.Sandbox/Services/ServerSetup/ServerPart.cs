using AgentsToolkit.Sandbox.Storage.Servers;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     The server part as a fake server keeps it: <c>~/.local/lib/agents-toolkit/&lt;build&gt;/</c> with the CLI and the
///     backend, <c>current</c> naming the build. The archive the tray sends is Linux's; a fake server runs this computer's
///     test build instead: on macOS and Linux the build's two files are links to the build the scenario names
///     (<see cref="ServerScenario.ServerPart" />), so a relay runs the real server part; on Windows (a played
///     backend) they are placeholders that only show the build is there.
/// </summary>
public static class ServerPart
{
    public const string Cli = "agents-toolkit-cli";
    public const string Server = "agents-toolkit-server";

    private static readonly string[] Kept = ["current", "incoming", "jobs", "dotfiles"];

    /// <summary>The installs' folder under the fake home.</summary>
    public static string Root(FakeServer server)
    {
        return Path.Combine(server.Home, ".local", "lib", "agents-toolkit");
    }

    /// <summary>The CLI by the path <c>current</c> gives it (what the relay and the server's terminals run).</summary>
    public static string CurrentCli(FakeServer server)
    {
        return Path.Combine(Root(server), "current", Cli);
    }

    /// <summary>The build installed and made current; the other builds removed.</summary>
    public static void Install(FakeServer server, ServerScenario scenario, string build)
    {
        var root = Root(server);
        var folder = Path.Combine(root, build);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        foreach (var name in new[] { Cli, Server })
        {
            var file = Path.Combine(folder, name);
            if (!OperatingSystem.IsWindows() && scenario.ServerPart is { } part)
                File.CreateSymbolicLink(file, Path.Combine(part, name));
            else
                File.WriteAllText(file, $"#!/bin/sh\n# the fake server's {name} of build {build}: played (docs/testing/harness/remote.md)\n");
        }

        MakeCurrent(root, build);
        foreach (var other in Directory.EnumerateDirectories(root))
        {
            var name = Path.GetFileName(other);
            if (name != build && !Kept.Contains(name) && new DirectoryInfo(other).LinkTarget is null)
                Directory.Delete(other, true);
        }
    }

    private static void MakeCurrent(string root, string build)
    {
        var current = Path.Combine(root, "current");
        var info = new DirectoryInfo(current);
        if (info.LinkTarget is not null) info.Delete();
        else if (info.Exists) info.Delete(true);

        if (OperatingSystem.IsWindows())
        {
            // No links needed where nothing runs from it: a copy of the placeholders names the build.
            Directory.CreateDirectory(current);
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, build)))
                File.Copy(file, Path.Combine(current, Path.GetFileName(file)));
            return;
        }

        Directory.CreateSymbolicLink(current, build);
    }
}
