using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Legacy;

/// <summary>
///     config.json <c>launchConfigs</c> (<see cref="LegacyConfigFile" />):
///     <c>
///         {"claude": {"default": "plan", "items": [{"id", "name", "args": [{"flag", "value"}],
///         "env": [{"name", "value"}]}], "subscriptions": {"work": "review", "main": ""}}}
///     </c>
///     (a subscription's own choice; "" = none). An agent with an empty list stays, so its presets do not come back.
///     Reading drops what is malformed one by one (an unknown agent, an item without a valid unique id or a name, a flag
///     or variable that is not a string); whether a configuration may be used is checked when it is
///     (<see cref="Core.Services.Launch.Configurations.LaunchConfigRules" />).
/// </summary>
internal static class LegacyLaunchConfigsJson
{
    private const int MaxEntries = 40;

    public static LaunchConfigs Read(JsonElement element)
    {
        var configs = LaunchConfigs.None;
        foreach (var entry in element.EnumerateObject())
        {
            if (AgentKinds.Parse(entry.Name) is not { } agent || !entry.Value.IsObject()) continue;

            var items = new List<LaunchConfig>();
            if (entry.Value.TryGetProperty("items", out var list) && list.ValueKind == JsonValueKind.Array)
                foreach (var item in list.EnumerateArray().Take(AgentLaunchConfigs.MaxItems))
                    if (ReadItem(item) is { } config && items.All(known => known.Id != config.Id))
                        items.Add(config);

            var agentConfigs = new AgentLaunchConfigs(items, null).WithDefault(entry.Value.Str("default"));
            if (entry.Value.Obj("subscriptions") is { } subscriptions && subscriptions.IsObject())
                foreach (var choice in subscriptions.EnumerateObject().Take(MaxEntries))
                    if (Ids.IsAccountId(choice.Name) && choice.Value.ValueKind == JsonValueKind.String)
                        agentConfigs = agentConfigs.WithSubscription(choice.Name, choice.Value.GetString());

            configs = configs.With(agent, agentConfigs);
        }

        return configs;
    }

    private static LaunchConfig? ReadItem(JsonElement item)
    {
        if (!item.IsObject()) return null;

        var id = item.Str("id");
        var name = item.Str("name")?.Trim();
        if (!LaunchConfigs.IsId(id) || string.IsNullOrEmpty(name)) return null;

        var arguments = Array(item, "args")
            .Select(argument => argument.Str("flag") is { Length: > 0 } flag
                ? new LaunchArgument(flag, argument.Str("value"))
                : null)
            .OfType<LaunchArgument>()
            .ToList();
        var environment = Array(item, "env")
            .Select(variable => variable.Str("name") is { Length: > 0 } variableName
                ? new EnvVariable(variableName, variable.Str("value") ?? "")
                : null)
            .OfType<EnvVariable>()
            .ToList();
        return new LaunchConfig(id!, name[..Math.Min(name.Length, LaunchConfig.MaxNameLength)], arguments,
            environment);
    }

    private static IEnumerable<JsonElement> Array(JsonElement item, string name)
    {
        return item.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(entry => entry.IsObject()).Take(MaxEntries)
            : [];
    }
}