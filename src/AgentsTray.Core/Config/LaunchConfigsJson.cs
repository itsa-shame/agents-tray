using System.Text.Json;
using AgentsTray.Core.Agents;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;

namespace AgentsTray.Core.Config;

/// <summary>
/// config <c>launchConfigs</c>: <c>{"claude": {"default": "plan", "items": [{"id", "name", "args": [{"flag", "value"}],
/// "env": [{"name", "value"}]}], "subscriptions": {"work": "review", "main": ""}}}</c> (a subscription's own choice; "" = none).
/// An agent with an empty list stays, so its presets do not come back. Reading drops what is malformed one by one (an unknown agent, an item without a valid
/// unique id or a name, a flag or variable that is not a string); whether a configuration may be used is checked when
/// it is (<see cref="LaunchConfigRules"/>).
/// </summary>
internal static class LaunchConfigsJson
{
    private const int MaxEntries = 40;

    public static LaunchConfigs Read(JsonElement element)
    {
        var configs = LaunchConfigs.None;
        foreach (var entry in element.EnumerateObject())
        {
            if (AgentKinds.Parse(entry.Name) is not { } agent || !entry.Value.IsObject())
            {
                continue;
            }

            var items = new List<LaunchConfig>();
            if (entry.Value.TryGetProperty("items", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray().Take(AgentLaunchConfigs.MaxItems))
                {
                    if (ReadItem(item) is { } config && items.All(known => known.Id != config.Id))
                    {
                        items.Add(config);
                    }
                }
            }

            var agentConfigs = new AgentLaunchConfigs(items, null).WithDefault(entry.Value.Str("default"));
            if (entry.Value.Obj("subscriptions") is { } subscriptions && subscriptions.IsObject())
            {
                foreach (var choice in subscriptions.EnumerateObject().Take(MaxEntries))
                {
                    if (Ids.IsAccountId(choice.Name) && choice.Value.ValueKind == JsonValueKind.String)
                    {
                        agentConfigs = agentConfigs.WithSubscription(choice.Name, choice.Value.GetString());
                    }
                }
            }

            configs = configs.With(agent, agentConfigs);
        }

        return configs;
    }

    public static Dictionary<string, object> Model(LaunchConfigs configs) =>
        configs.Agents.OrderBy(entry => entry.Key).ToDictionary(entry => AgentKinds.Code(entry.Key), entry => (object)AgentModel(entry.Value));

    private static Dictionary<string, object> AgentModel(AgentLaunchConfigs configs)
    {
        var model = new Dictionary<string, object>
        {
            ["items"] = configs.Items.Select(item => new Dictionary<string, object>
            {
                ["id"] = item.Id,
                ["name"] = item.Name,
                ["args"] = item.Arguments.Select(argument => argument.HasValue
                    ? new Dictionary<string, string> { ["flag"] = argument.Flag, ["value"] = argument.Value! }
                    : new Dictionary<string, string> { ["flag"] = argument.Flag }).ToList(),
                ["env"] = item.Environment.Select(variable => new Dictionary<string, string> { ["name"] = variable.Name, ["value"] = variable.Value }).ToList(),
            }).ToList(),
        };
        if (configs.DefaultId is { } id)
        {
            model["default"] = id;
        }

        if (configs.Subscriptions.Count > 0)
        {
            model["subscriptions"] = configs.Subscriptions.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        return model;
    }

    private static LaunchConfig? ReadItem(JsonElement item)
    {
        if (!item.IsObject())
        {
            return null;
        }

        var id = item.Str("id");
        var name = item.Str("name")?.Trim();
        if (!LaunchConfigs.IsId(id) || string.IsNullOrEmpty(name))
        {
            return null;
        }

        var arguments = Array(item, "args")
            .Select(argument => argument.Str("flag") is { Length: > 0 } flag ? new LaunchArgument(flag, argument.Str("value")) : null)
            .OfType<LaunchArgument>()
            .ToList();
        var environment = Array(item, "env")
            .Select(variable => variable.Str("name") is { Length: > 0 } variableName ? new EnvVariable(variableName, variable.Str("value") ?? "") : null)
            .OfType<EnvVariable>()
            .ToList();
        return new LaunchConfig(id!, name[..Math.Min(name.Length, LaunchConfigRules.MaxNameLength)], arguments, environment);
    }

    private static IEnumerable<JsonElement> Array(JsonElement item, string name) =>
        item.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(entry => entry.IsObject()).Take(MaxEntries)
            : [];
}
