using System.Text.Json.Nodes;

namespace AgentsTray.Sandbox.Services.ServerSide;

/// <summary>
///     A server's terminal command (Core's RemoteCommand.Of: a sign-in, setup-token, a CLI's install, switch or uninstall
///     the server's backend described): <c>cd &lt;folder&gt; &amp;&amp; exec [env NAME=value… -u NAME…] &lt;program&gt;
///     &lt;arguments…&gt;</c>, the program by its absolute path on the server, run on the fake server with its variables.
/// </summary>
public static class TerminalCommand
{
    /// <summary>The folder (null: the home) and the words after <c>exec</c>; null when the words are not such a command.</summary>
    public static (string? Folder, IReadOnlyList<string> Exec)? Parse(IReadOnlyList<string> words)
    {
        return words.ToArray() switch
        {
            ["cd", var folder, "&&", "exec", .. var rest] when rest.Length > 0 => (folder, rest),
            ["exec", var program, .. var rest] when program.StartsWith('/') => (null, [program, .. rest]),
            _ => null
        };
    }

    public static async Task<int> RunAsync(ServerSession session, string? folder, IReadOnlyList<string> exec)
    {
        var environment = new Dictionary<string, string?>(
            ServerEnvironment.For(session.Server, session.Settings.HostName, session.Settings.Port, session.Terminal),
            StringComparer.Ordinal);
        var words = exec.ToList();
        if (words[0] == "env")
        {
            words.RemoveAt(0);
            while (words.Count > 0 && (words[0] == "-u" || words[0].Contains('=')))
            {
                if (words[0] == "-u" && words.Count > 1)
                {
                    environment.Remove(words[1]);
                    words.RemoveRange(0, 2);
                    continue;
                }

                var equals = words[0].IndexOf('=');
                environment[words[0][..equals]] = words[0][(equals + 1)..];
                words.RemoveAt(0);
            }
        }

        if (words.Count == 0) return 0;

        var program = session.Server.OnDisk(words[0]);
        if (OperatingSystem.IsWindows() && !File.Exists(program) && File.Exists(program + ".exe")) program += ".exe";
        // "command": the call's "program" is the stand-in's own name (ssh), set by the record.
        session.Record("terminal", new JsonObject { ["command"] = words[0], ["arguments"] = new JsonArray(words.Skip(1).Select(w => (JsonNode?)w).ToArray()) });
        var cwd = folder is null ? session.Server.Home : session.Server.OnDisk(folder);
        return await ServerProcess.RunAsync(session, program, words.Skip(1).ToList(), environment, cwd);
    }
}
