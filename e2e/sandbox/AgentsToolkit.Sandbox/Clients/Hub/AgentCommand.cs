using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Clients.Hub;

/// <summary>One step of an emulator's script, as the hub sends it: <c>{"id": "c1", "type": "prompt", ...}</c>.</summary>
public sealed record AgentCommand(string Id, string Type, JsonObject Body)
{
    public static AgentCommand From(JsonObject json)
    {
        return new AgentCommand(json["id"]?.GetValue<string>() ?? "", json["type"]?.GetValue<string>() ?? "", json);
    }

    public string? String(string name)
    {
        return Body[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    public long? Long(string name)
    {
        return Body[name] is JsonValue value && value.TryGetValue<long>(out var number) ? number : null;
    }

    public double? Number(string name)
    {
        return Body[name] is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;
    }

    public JsonObject? Object(string name)
    {
        return Body[name] as JsonObject;
    }
}
