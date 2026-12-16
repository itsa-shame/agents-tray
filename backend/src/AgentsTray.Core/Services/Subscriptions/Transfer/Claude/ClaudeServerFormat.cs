using System.Text.Json.Nodes;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Claude;

/// <summary>
///     An MCP server in Claude Code's <c>.claude.json</c>: <c>type</c> (<c>stdio</c>, <c>http</c>, <c>sse</c>; none
///     with a <c>command</c> is stdio) with <c>command</c>, <c>args</c> and <c>env</c>, or <c>url</c> and
///     <c>headers</c>. Any other type (a WebSocket, an SDK server) is Claude Code's alone.
/// </summary>
public sealed class ClaudeServerFormat : IServerJsonFormat
{
    public string Name => "claude-server";

    private const string TypeKey = "type";
    private const string CommandKey = "command";
    private const string ArgsKey = "args";
    private const string EnvKey = "env";
    private const string UrlKey = "url";
    private const string HeadersKey = "headers";
    private const string Stdio = "stdio";
    private const string Http = "http";
    private const string Sse = "sse";

    public bool Takes(PortableServerKind kind)
    {
        return true;
    }

    public PortableServer? Parse(string name, JsonObject entry)
    {
        var type = ServerJson.Text(entry[TypeKey]);
        PortableServerKind? kind = type switch
        {
            Stdio => PortableServerKind.Stdio,
            Http => PortableServerKind.Http,
            Sse => PortableServerKind.Sse,
            "" when entry[CommandKey] is not null => PortableServerKind.Stdio,
            "" when entry[UrlKey] is not null => PortableServerKind.Http,
            _ => null
        };
        if (kind is null) return null;

        return kind == PortableServerKind.Stdio
            ? new PortableServer(name, kind.Value)
            {
                Command = ServerJson.Text(entry[CommandKey]),
                Arguments = ServerJson.Texts(entry[ArgsKey]),
                Environment = ServerJson.Map(entry[EnvKey]),
                Extras = ServerJson.Extras(entry, TypeKey, CommandKey, ArgsKey, EnvKey)
            }
            : new PortableServer(name, kind.Value)
            {
                Url = ServerJson.Text(entry[UrlKey]),
                Headers = ServerJson.Map(entry[HeadersKey]),
                Extras = ServerJson.Extras(entry, TypeKey, UrlKey, HeadersKey)
            };
    }

    public JsonObject Compose(PortableServer server)
    {
        if (server.Kind == PortableServerKind.Stdio)
            return new JsonObject
            {
                [TypeKey] = Stdio,
                [CommandKey] = server.Command,
                [ArgsKey] = ServerJson.Array(server.Arguments),
                [EnvKey] = ServerJson.Object(server.Environment)
            };

        var entry = new JsonObject
        {
            [TypeKey] = server.Kind == PortableServerKind.Sse ? Sse : Http,
            [UrlKey] = server.Url
        };
        if (server.Headers.Count > 0) entry[HeadersKey] = ServerJson.Object(server.Headers);
        return entry;
    }
}
