using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>
///     The tray's MCP server as an agent's settings name it (docs/open-session/PLAN.md): the CLI's <c>mcp</c> with the
///     tools the user allowed.
/// </summary>
public sealed record ToolsServer(string Command, IReadOnlyList<string> Arguments)
{
    /// <summary>The server's name in every agent.</summary>
    public const string Name = "agents-toolkit";

    public const string CommandName = "mcp";
    public const string OpenSessionFlag = "--open-session";
    public const string HeadlessFlag = "--headless";

    /// <summary>The entry on a server: its tools ask the server's part, and reach that server only.</summary>
    public const string ServerFlag = "--server";

    /// <summary>
    ///     How long an agent waits for a tool: longer than the 45 s a tool of the server may take (Codex waits 60 s by
    ///     itself, the Antigravity CLI less).
    /// </summary>
    public static readonly TimeSpan ToolTime = TimeSpan.FromSeconds(120);

    /// <summary>The CLI's file name without its extension: what tells the tray's entry, of any install, from a user's own.</summary>
    private const string Cli = "agents-toolkit-cli";

    /// <summary>Null when nothing is allowed: no entry.</summary>
    /// <param name="onServer">The entry of an agent on a server.</param>
    public static ToolsServer? For(string cli, AgentSessions allowed, bool onServer = false)
    {
        if (!allowed.Any) return null;

        string[] server = onServer ? [ServerFlag] : [];
        string[] open = allowed.Open ? [OpenSessionFlag] : [];
        string[] headless = allowed.Headless ? [HeadlessFlag] : [];
        return new ToolsServer(cli, [CommandName, .. server, .. open, .. headless]);
    }

    /// <summary>Whether an entry's command runs the tray's CLI.</summary>
    public static bool IsOwn(string? command)
    {
        return command?.Contains(Cli, StringComparison.OrdinalIgnoreCase) == true;
    }
}
