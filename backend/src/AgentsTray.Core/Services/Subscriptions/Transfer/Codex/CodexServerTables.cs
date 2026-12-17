using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

/// <summary>
///     The MCP servers of a Codex <c>config.toml</c>: the table <c>[mcp_servers.&lt;name&gt;]</c> of each (its
///     <c>command</c>, <c>args</c> and <c>env</c>, or its <c>url</c> and <c>http_headers</c>) with the tables under it
///     (<c>.env</c>, <c>.http_headers</c>, <c>.tools.*</c>). Read and replaced by whole tables, line by line, so every
///     other line of the file stays as it was.
/// </summary>
internal sealed class CodexServerTables
{
    /// <summary>The servers' names, in the file's order.</summary>
    public IReadOnlyList<string> Names => _tables.Where(IsServerTable)
        .Select(table => table![1])
        .Distinct(StringComparer.Ordinal)
        .ToList();

    public const string Format = "codex-server";

    private const string Root = "mcp_servers";
    private const string CommandKey = "command";
    private const string ArgsKey = "args";
    private const string EnvKey = "env";
    private const string UrlKey = "url";
    private const string HeadersKey = "http_headers";

    private readonly List<string> _lines;
    private readonly string _newline;

    /// <summary>For each line, the header path of the table it belongs to; null before the first header.</summary>
    private readonly List<IReadOnlyList<string>?> _tables;

    public CodexServerTables(string? toml)
    {
        var text = toml ?? "";
        _newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        _lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        _tables = [];
        IReadOnlyList<string>? current = null;
        foreach (var line in _lines)
        {
            if (line.TrimStart().StartsWith('[')) current = TomlLite.Header(line) ?? [];
            _tables.Add(current);
        }
    }

    /// <summary>The lines of a server's tables, without the empty lines after them; none when it has no table.</summary>
    public IReadOnlyList<string> LinesOf(string name)
    {
        var own = _lines.Where((_, index) => IsOf(_tables[index], name)).ToList();
        while (own.Count > 0 && own[^1].Trim().Length == 0) own.RemoveAt(own.Count - 1);
        return own;
    }

    /// <summary>A server read from its tables.</summary>
    /// <exception cref="FormatException">Its tables are not the TOML <see cref="TomlLite" /> reads.</exception>
    public PortableServer Server(string name)
    {
        var command = "";
        var url = "";
        IReadOnlyList<string> arguments = [];
        var environment = new List<KeyValuePair<string, string>>();
        var headers = new List<KeyValuePair<string, string>>();
        var extras = new List<string>();
        foreach (var (table, body) in Bodies(name))
        foreach (var pair in TomlLite.Table(body))
        {
            // A key's full path under the server: a table below it puts its own name first.
            var path = table.Skip(2).Concat(pair.Path).ToList();
            switch (path[0])
            {
                case CommandKey when path.Count == 1 && pair.Value is string text:
                    command = text;
                    break;
                case UrlKey when path.Count == 1 && pair.Value is string text:
                    url = text;
                    break;
                case ArgsKey when path.Count == 1 && pair.Value is List<object> values:
                    arguments = values.OfType<string>().ToList();
                    break;
                case EnvKey:
                    environment.AddRange(Map(path, pair.Value));
                    break;
                case HeadersKey:
                    headers.AddRange(Map(path, pair.Value));
                    break;
                default:
                    if (!extras.Contains(path[0])) extras.Add(path[0]);
                    break;
            }
        }

        var native = new PortableNative(Format, string.Join('\n', LinesOf(name)));
        return url.Length > 0 && command.Length == 0
            ? new PortableServer(name, PortableServerKind.Http)
                { Url = url, Headers = headers, Extras = extras, Native = native }
            : new PortableServer(name, PortableServerKind.Stdio)
            {
                Command = command, Arguments = arguments, Environment = environment, Extras = extras,
                Native = native
            };
    }

    /// <summary>The file's text with the lines in place of the server's tables (after the rest), or without them.</summary>
    public string With(string name, IReadOnlyList<string> block)
    {
        var kept = _lines.Where((_, index) => !IsOf(_tables[index], name)).ToList();
        while (kept.Count > 0 && kept[^1].Trim().Length == 0) kept.RemoveAt(kept.Count - 1);
        if (block.Count > 0)
        {
            if (kept.Count > 0) kept.Add("");
            kept.AddRange(block);
        }

        return kept.Count == 0 ? "" : string.Join(_newline, kept) + _newline;
    }

    /// <summary>The lines of a server that came from another agent: one table, its maps inline.</summary>
    public static IReadOnlyList<string> Compose(PortableServer server)
    {
        var lines = new List<string> { $"[{Root}.{TomlLite.Key(server.Name)}]" };
        if (server.Kind == PortableServerKind.Stdio)
        {
            lines.Add($"{CommandKey} = {TomlLite.Text(server.Command)}");
            if (server.Arguments.Count > 0)
                lines.Add($"{ArgsKey} = [{string.Join(", ", server.Arguments.Select(TomlLite.Text))}]");
            if (server.Environment.Count > 0) lines.Add($"{EnvKey} = {Inline(server.Environment)}");
        }
        else
        {
            lines.Add($"{UrlKey} = {TomlLite.Text(server.Url)}");
            if (server.Headers.Count > 0) lines.Add($"{HeadersKey} = {Inline(server.Headers)}");
        }

        return lines;
    }

    private static string Inline(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        return "{ " + string.Join(", ", pairs.Select(pair => $"{TomlLite.Key(pair.Key)} = {TomlLite.Text(pair.Value)}")) + " }";
    }

    /// <summary>
    ///     The strings of a map given as an inline table (<c>env = { A = "1" }</c>), key by key
    ///     (<c>env.A = "1"</c>) or as a table of its own (<c>[mcp_servers.x.env]</c>).
    /// </summary>
    private static IEnumerable<KeyValuePair<string, string>> Map(IReadOnlyList<string> path, object value)
    {
        return value switch
        {
            string text when path.Count == 2 => [KeyValuePair.Create(path[1], text)],
            List<TomlLite.Pair> pairs when path.Count == 1 => pairs
                .Where(pair => pair.Path.Count == 1 && pair.Value is string)
                .Select(pair => KeyValuePair.Create(pair.Path[0], (string)pair.Value)),
            _ => []
        };
    }

    /// <summary>Each of the server's tables (its header's path) with the lines under its header.</summary>
    private IEnumerable<(IReadOnlyList<string> Table, string Body)> Bodies(string name)
    {
        var index = 0;
        while (index < _lines.Count)
        {
            if (!IsOf(_tables[index], name))
            {
                index++;
                continue;
            }

            var table = _tables[index]!;
            var start = ++index;
            while (index < _lines.Count && ReferenceEquals(_tables[index], table)) index++;
            yield return (table, string.Join('\n', _lines.Skip(start).Take(index - start)));
        }
    }

    private static bool IsServerTable(IReadOnlyList<string>? table)
    {
        return table is { Count: >= 2 } && table[0] == Root;
    }

    private static bool IsOf(IReadOnlyList<string>? table, string name)
    {
        return IsServerTable(table) && table![1] == name;
    }
}
