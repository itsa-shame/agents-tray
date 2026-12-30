using System.Diagnostics;
using System.Text;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.ServerSide;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     An agent's vendor installer on a fake server (setup's agent step): the agent's stand-in put where each installer
///     puts its CLI — Claude's build in <c>~/.local/share/claude/versions/&lt;v&gt;</c> with the launcher
///     <c>~/.local/bin/claude</c> linked to it (a copy on Windows), Codex's and the Antigravity CLI's in
///     <c>~/.local/bin</c> — carrying the version the scenario names the way the hub's builds carry theirs
///     (<see cref="EmulatorVersion" />); then its <c>--version</c> line as the step reports it.
/// </summary>
public sealed class AgentInstall(ServerSession session)
{
    private static readonly IReadOnlyDictionary<string, string> DefaultVersions = new Dictionary<string, string>
    {
        ["claude"] = "2.1.2", ["codex"] = "0.171.0", ["agy"] = "1.5.25"
    };

    /// <summary>The step's exit code.</summary>
    public int Install(string command)
    {
        if (!DefaultVersions.TryGetValue(command, out var fallback))
        {
            session.Error($"agents-toolkit: {command} is not an agent");
            return 1;
        }

        var version = session.Scenario.Agents.GetValueOrDefault(command, fallback);
        session.Print($"running the {command} installer (attempt 1)");
        var launcher = Place(command, version);
        session.Update(state => state with { Agents = new Dictionary<string, string>(state.Agents) { [command] = version } });
        session.Print("agents-toolkit-version: " + (VersionLine(launcher) ?? version));
        return 0;
    }

    /// <summary>The agent's executable on the server as the server names it (<c>~/.local/bin/&lt;command&gt;</c>).</summary>
    public static string LauncherOf(string home, string command)
    {
        return Path.Combine(home, ".local", "bin", command + (OperatingSystem.IsWindows() ? ".exe" : ""));
    }

    private string Place(string command, string version)
    {
        var home = session.Server.Home;
        var launcher = LauncherOf(home, command);
        var build = command == "claude"
            ? Path.Combine(home, ".local", "share", "claude", "versions", version + (OperatingSystem.IsWindows() ? ".exe" : ""))
            : launcher;
        WriteBuild(build, version);
        if (build == launcher) return launcher;

        Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
        if (File.Exists(launcher) || new FileInfo(launcher).LinkTarget is not null) File.Delete(launcher);
        if (OperatingSystem.IsWindows()) File.Copy(build, launcher);
        else File.CreateSymbolicLink(launcher, build);
        return launcher;
    }

    /// <summary>This stand-in's own file, with the version's trailer (a few padding bytes, then the marker line).</summary>
    private static void WriteBuild(string file, string version)
    {
        var self = Environment.ProcessPath ?? throw new InvalidOperationException("No executable to copy.");
        ExecutableFile.Replace(self, file);
        using var stream = new FileStream(file, FileMode.Append, FileAccess.Write);
        stream.Write(Encoding.ASCII.GetBytes("\n" + new string('-', 16) + EmulatorVersion.Marker + version + "\n"));
    }

    private string? VersionLine(string launcher)
    {
        var info = PipedProcess.StartInfo(launcher, session.Server.Home);
        info.ArgumentList.Add("--version");
        try
        {
            using var process = Process.Start(info);
            if (process is null) return null;

            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(10_000);
            return output.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            session.Logger.LogDebug(error, "agent install: {Launcher} --version did not run", launcher);
            return null;
        }
    }
}
