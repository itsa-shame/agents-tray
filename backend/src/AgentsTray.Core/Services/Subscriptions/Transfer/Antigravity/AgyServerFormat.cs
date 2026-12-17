using System.Text.Json.Nodes;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;

/// <summary>
///     An MCP server in Antigravity's <c>config/mcp_config.json</c>: <c>command</c>, <c>args</c> and <c>env</c>, or
///     <c>serverUrl</c> and <c>headers</c> (an entry written by hand may say <c>url</c> or <c>httpUrl</c>, which are
///     read too). The older SSE transport is not written.
/// </summary>
public sealed class AgyServerFormat : IServerJsonFormat
{
    public string Name => "agy-server";

    private const string CommandKey = "command";
    private const string ArgsKey = "args";
    private const string EnvKey = "env";
    private const string ServerUrlKey = "serverUrl";
    private const string UrlKey = "url";
    private const string HttpUrlKey = "httpUrl";
    private const string HeadersKey = "headers";

    public bool Takes(PortableServerKind kind)
    {
        return kind != PortableServerKind.Sse;
    }

    public PortableServer? Parse(string name, JsonObject entry)
    {
        if (entry[CommandKey] is not null)
            return new PortableServer(name, PortableServerKind.Stdio)
            {
                Command = ServerJson.Text(entry[CommandKey]),
                Arguments = ServerJson.Texts(entry[ArgsKey]),
                Environment = ServerJson.Map(entry[EnvKey]),
                Extras = ServerJson.Extras(entry, CommandKey, ArgsKey, EnvKey)
            };

        var url = ServerJson.Text(entry[ServerUrlKey] ?? entry[HttpUrlKey] ?? entry[UrlKey]);
        return url.Length == 0
            ? null
            : new PortableServer(name, PortableServerKind.Http)
            {
                Url = url,
                Headers = ServerJson.Map(entry[HeadersKey]),
                Extras = ServerJson.Extras(entry, ServerUrlKey, HttpUrlKey, UrlKey, HeadersKey)
            };
    }

    public JsonObject Compose(PortableServer server)
    {
        if (server.Kind == PortableServerKind.Stdio)
        {
            var program = new JsonObject
            {
                [CommandKey] = server.Command,
                [ArgsKey] = ServerJson.Array(server.Arguments)
            };
            if (server.Environment.Count > 0) program[EnvKey] = ServerJson.Object(server.Environment);
            return program;
        }

        var entry = new JsonObject { [ServerUrlKey] = server.Url };
        if (server.Headers.Count > 0) entry[HeadersKey] = ServerJson.Object(server.Headers);
        return entry;
    }
}
