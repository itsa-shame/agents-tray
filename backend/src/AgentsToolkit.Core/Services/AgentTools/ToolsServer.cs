using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>
///     The tray's MCP server as an agent's settings name it (docs/open-session/PLAN.md): the CLI's <c>mcp</c> with the
///     tools the user allowed.
/// </summary>
/// <param name="Token">
///     The user's token (docs/mcp-tokens/PLAN.md), in the entry's variables: every program of the machine can read a
///     command line. Null on a server, whose agents have none.
/// </param>
public sealed record ToolsServer(string Command, IReadOnlyList<string> Arguments, string? Token = null)
{
    /// <summary>The server's name in every agent.</summary>
    public const string Name = "agents-toolkit";

    public const string CommandName = "mcp";
    public const string OpenSessionFlag = "--open-session";
    public const string SendFlag = "--send";
    public const string HeadlessFlag = "--headless";

    /// <summary>The entry on a server: its tools ask the server's part, and reach that server only.</summary>
    public const string ServerFlag = "--server";

    /// <summary>The variable the token stands in.</summary>
    public const string TokenVariable = "AGENTS_TOOLKIT_TOKEN";

    /// <summary>
    ///     How long an agent waits for a tool: longer than the 45 s a tool of the server may take (Codex waits 60 s by
    ///     itself, the Antigravity CLI less).
    /// </summary>
    public static readonly TimeSpan ToolTime = TimeSpan.FromSeconds(120);

    /// <summary>The CLI's file name without its extension: what tells the tray's entry, of any install, from a user's own.</summary>
    private const string Cli = "agents-toolkit-cli";

    /// <summary>The entry of a subscription that was given the token; null when the token allows nothing.</summary>
    public static ToolsServer? For(string cli, AgentSessions allowed, string token)
    {
        return allowed.Any ? new ToolsServer(cli, [CommandName, .. Flags(allowed)], token) : null;
    }

    /// <summary>The entry of the agents on a server; null when they may do nothing.</summary>
    public static ToolsServer? OnServer(string cli, AgentSessions allowed)
    {
        return allowed.Any ? new ToolsServer(cli, [CommandName, ServerFlag, .. Flags(allowed)]) : null;
    }

    /// <summary>Whether an entry's command runs the tray's CLI.</summary>
    public static bool IsOwn(string? command)
    {
        return command?.Contains(Cli, StringComparison.OrdinalIgnoreCase) == true;
    }

    /// <summary>The entry in the shape most programs take (<c>mcpServers</c>), for the user to paste into another one.</summary>
    public string ToJson()
    {
        return MemoryJson.Edit(null, Name, root => root["mcpServers"] = new JsonObject { [Name] = Entry() })!;
    }

    /// <summary>The command, its arguments and the token's variable.</summary>
    internal JsonObject Entry()
    {
        var entry = new JsonObject { ["command"] = Command, ["args"] = MemoryJson.Strings(Arguments) };
        if (Token is not null) entry["env"] = new JsonObject { [TokenVariable] = Token };
        return entry;
    }

    /// <summary>Without the token: this is what the log says.</summary>
    public override string ToString()
    {
        return string.Join(' ', Arguments);
    }

    private static IEnumerable<string> Flags(AgentSessions allowed)
    {
        if (allowed.Open) yield return OpenSessionFlag;
        if (allowed is { Open: true, Send: true }) yield return SendFlag;
        if (allowed.Headless) yield return HeadlessFlag;
    }
}
