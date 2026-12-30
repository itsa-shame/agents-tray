using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     An entry as JSON, the way the toolkit's files keep it and a server's part gets it: its type and name, its form's
///     fields (a skill's files in base64), and its own text when it has one.
/// </summary>
public static class ItemJson
{
    private const string TypeKey = "type";
    private const string NameKey = "name";
    private const string NativeKey = "native";

    public static JsonObject Write(PortableItem item)
    {
        var json = new JsonObject { [NameKey] = item.Name };
        switch (item)
        {
            case PortableSkill skill:
                json[TypeKey] = "skill";
                json["files"] = new JsonArray(skill.Files.Select(file => (JsonNode)new JsonObject
                {
                    ["path"] = file.Path, ["content"] = Convert.ToBase64String(file.Content)
                }).ToArray());
                break;
            case PortableRule rule:
                json[TypeKey] = "rule";
                json["body"] = rule.Body;
                json["globs"] = Strings(rule.Globs);
                json["onDemand"] = rule.OnDemand;
                break;
            case PortableAgent agent:
                json[TypeKey] = "agent";
                json["description"] = agent.Description;
                json["instructions"] = agent.Instructions;
                json["extras"] = Strings(agent.Extras);
                break;
            case PortableServer server:
                WriteServer(json, server);
                break;
            default:
                throw new ArgumentException($"No JSON for a {item.GetType().Name}.", nameof(item));
        }

        if (item.Native is { } native)
            json[NativeKey] = new JsonObject { ["format"] = native.Format, ["text"] = native.Text };
        return json;
    }

    /// <exception cref="FormatException">The JSON is no entry this writes.</exception>
    public static PortableItem Read(JsonObject json)
    {
        var name = Text(json, NameKey);
        PortableItem item = Text(json, TypeKey) switch
        {
            "skill" => new PortableSkill(name, Array(json, "files").Select(file => new PortableFile(
                InsideSkill(Text(file, "path")), Convert.FromBase64String(Text(file, "content")))).ToList()),
            "rule" => new PortableRule(name, Text(json, "body"), StringsOf(json, "globs"))
            {
                OnDemand = json["onDemand"]?.GetValue<bool>() ?? false
            },
            "agent" => new PortableAgent(name, Text(json, "description"), Text(json, "instructions"))
            {
                Extras = StringsOf(json, "extras")
            },
            "server" => ReadServer(json, name),
            var type => throw new FormatException($"'{type}' is no type of entry.")
        };
        return json[NativeKey] is JsonObject native
            ? item with { Native = new PortableNative(Text(native, "format"), Text(native, "text")) }
            : item;
    }

    private static void WriteServer(JsonObject json, PortableServer server)
    {
        json[TypeKey] = "server";
        json["kind"] = server.Kind.ToString();
        json["command"] = server.Command;
        json["args"] = Strings(server.Arguments);
        json["env"] = Pairs(server.Environment);
        json["url"] = server.Url;
        json["headers"] = Pairs(server.Headers);
        json["extras"] = Strings(server.Extras);
    }

    private static PortableServer ReadServer(JsonObject json, string name)
    {
        if (!Enum.TryParse<PortableServerKind>(Text(json, "kind"), out var kind))
            throw new FormatException($"'{Text(json, "kind")}' is no kind of server.");

        return new PortableServer(name, kind)
        {
            Command = Text(json, "command"),
            Arguments = StringsOf(json, "args"),
            Environment = PairsOf(json, "env"),
            Url = Text(json, "url"),
            Headers = PairsOf(json, "headers"),
            Extras = StringsOf(json, "extras")
        };
    }

    /// <summary>
    ///     A skill's file path as it came over the wire: relative, '/' between the parts, none of them empty or a dot
    ///     folder, so a written skill never reaches out of its own folder.
    /// </summary>
    /// <exception cref="FormatException">The path would leave the skill's folder.</exception>
    private static string InsideSkill(string path)
    {
        var parts = path.Split('/');
        return path.Length > 0 && !path.Contains('\\') && !path.Contains(':') &&
               parts.All(part => part.Length > 0 && part is not ("." or ".."))
            ? path
            : throw new FormatException($"'{path}' is no path inside a skill.");
    }

    private static JsonArray Strings(IEnumerable<string> values)
    {
        return new JsonArray(values.Select(value => (JsonNode)JsonValue.Create(value)).ToArray());
    }

    private static JsonArray Pairs(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        return new JsonArray(pairs.Select(pair => (JsonNode)Strings([pair.Key, pair.Value])).ToArray());
    }

    private static string Text(JsonObject json, string key)
    {
        return json[key] is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : throw new FormatException($"The entry has no '{key}'.");
    }

    private static IEnumerable<JsonObject> Array(JsonObject json, string key)
    {
        return (json[key] as JsonArray ?? throw new FormatException($"The entry has no '{key}'.")).OfType<JsonObject>();
    }

    private static List<string> StringsOf(JsonObject json, string key)
    {
        return (json[key] as JsonArray ?? []).Select(node => node?.GetValue<string>() ?? "").ToList();
    }

    private static List<KeyValuePair<string, string>> PairsOf(JsonObject json, string key)
    {
        return (json[key] as JsonArray ?? []).OfType<JsonArray>()
            .Where(pair => pair.Count == 2)
            .Select(pair => KeyValuePair.Create(pair[0]?.GetValue<string>() ?? "", pair[1]?.GetValue<string>() ?? ""))
            .ToList();
    }
}
