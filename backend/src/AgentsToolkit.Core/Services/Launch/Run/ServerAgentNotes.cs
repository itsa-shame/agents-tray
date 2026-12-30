using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Launch.Run;

/// <summary>
///     What an agent on a server is told and started with (docs/remote-agents/PLAN.md, decision 24): two lines in its
///     global instructions, between marker lines the rest of the file keeps around them, on how it installs system
///     packages (the root helper's <c>packages</c>, run outside its sandbox) and what <c>sudo</c> does there (no
///     password where the service user may, else nothing). Only what the agent can act on: who set the server up and
///     under which account it runs is not its business. And Codex, without a configuration of its subscription, in its sandbox asking before it leaves
///     it, so its request for more rights reaches the person instead of being turned down.
/// </summary>
/// <param name="Home">The service user's home.</param>
/// <param name="Sudo">The service user may run anything as root without a password (asked for in Add machine).</param>
public sealed record ServerAgentNotes(string Home, bool Sudo)
{
    /// <summary>The block's first and last lines: they say that the lines between are kept by a program, not by whom.</summary>
    public const string Begin = "<!-- managed block: begin -->";

    public const string End = "<!-- managed block: end -->";

    /// <summary>
    ///     How the first line of an earlier build's block starts (it named the tray and went on with an explanation),
    ///     and that block's last line: found only to put this build's block in its place.
    /// </summary>
    public const string EarlierBegin = "<!-- agents-tray: begin";

    public const string EarlierEnd = "<!-- agents-tray: end -->";

    /// <summary>The root helper, which installs packages as root without a password (its one sudoers rule).</summary>
    public static string Helper { get; } =
        File.Exists(ServerNames.Old.HelperPath) ? ServerNames.Old.HelperPath : ServerNames.Current.HelperPath;

    /// <summary>The preset Codex starts with on a server when its subscription has no configuration.</summary>
    public const string CodexPreset = "workspace-write";

    /// <summary>The block written into the instructions.</summary>
    public string Block =>
        string.Join('\n',
        [
            Begin,
            "## System packages and root",
            "",
            $"- To install apt packages, run `sudo {Helper} packages <name>...`: package names only, no apt options, " +
            "no password. It does not work inside the sandbox: ask to run it outside.",
            Sudo
                ? "- For anything else that needs root, `sudo` takes no password here. It too runs outside the sandbox."
                : "- Nothing else runs as root: `sudo` asks for a password nobody can type here.",
            End
        ]) + "\n";

    /// <summary>The configuration a launch without one gets on a server: Codex's sandbox with requests; none for the others.</summary>
    public static LaunchConfig? DefaultConfig(AgentKind agent)
    {
        return agent == AgentKind.Codex ? LaunchPresets.For(agent).FirstOrDefault(c => c.Id == CodexPreset) : null;
    }

    /// <summary>The agent's global instructions file: Claude's CLAUDE.md, Codex's AGENTS.md, Antigravity's GEMINI.md.</summary>
    /// <param name="accountFolder">A subscription's own folder; null for the main one (and a Claude token).</param>
    public string FileFor(AgentKind agent, string? accountFolder)
    {
        return agent switch
        {
            AgentKind.Claude => Path.Combine(accountFolder ?? Path.Combine(Home, ".claude"), "CLAUDE.md"),
            AgentKind.Codex => Path.Combine(accountFolder ?? Path.Combine(Home, ".codex"), "AGENTS.md"),
            _ => Path.Combine(accountFolder ?? Path.Combine(Home, ".gemini"), "GEMINI.md")
        };
    }

    /// <summary>
    ///     The file's text with the block in place of the one there (this build's, or an earlier build's under its own
    ///     markers), else after the rest, else alone.
    /// </summary>
    public static string With(string? existing, string block)
    {
        if (string.IsNullOrEmpty(existing)) return block;

        foreach (var (first, last) in new[] { (Begin, End), (EarlierBegin, EarlierEnd) })
        {
            var begin = existing.IndexOf(first, StringComparison.Ordinal);
            var end = begin < 0 ? -1 : existing.IndexOf(last, begin, StringComparison.Ordinal);
            if (begin < 0 || end <= begin) continue;

            var after = end + last.Length;
            if (after < existing.Length && existing[after] == '\n') after++;
            return existing[..begin] + block + existing[after..];
        }

        var separator = existing.EndsWith("\n\n", StringComparison.Ordinal) ? ""
            : existing.EndsWith('\n') ? "\n" : "\n\n";
        return existing + separator + block;
    }

    /// <summary>The block written where the agent reads it, when it differs; a file that cannot be written is logged.</summary>
    public void Write(AgentKind agent, string? accountFolder, ILogger logger)
    {
        var file = FileFor(agent, accountFolder);
        try
        {
            var existing = File.Exists(file) ? File.ReadAllText(file) : null;
            var text = With(existing, Block);
            if (text == existing) return;

            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("The agent's notes could not be written to {File}: {Problem}", file, error.Message);
        }
    }
}
