using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Memory.Connection;

/// <summary>
///     Hooks kept as Claude Code and Codex keep them: a <c>hooks</c> object of events, each a list of groups
///     (<c>{"matcher": …, "hooks": [handler, …]}</c>). The tray's handlers are those whose command names a program of
///     its memory folder; every other handler, group and event stays.
/// </summary>
internal static class GroupedHooksJson
{
    private const string Key = "hooks";

    /// <summary>The tray's handlers taken out, then <paramref name="handlers" /> added, each in a group of its own.</summary>
    public static void Apply(JsonObject root, MemoryLink link, IEnumerable<(string Event, JsonObject Handler)> handlers)
    {
        var events = root[Key] as JsonObject;
        if (events is not null) RemoveOwn(events, link);

        foreach (var (name, handler) in handlers)
        {
            if (events is null)
            {
                events = [];
                root[Key] = events;
            }

            if (events[name] is not JsonArray groups)
            {
                groups = [];
                events[name] = groups;
            }

            groups.Add(new JsonObject { ["matcher"] = "", [Key] = new JsonArray(handler) });
        }

        if (events is { Count: 0 }) root.Remove(Key);
    }

    private static void RemoveOwn(JsonObject events, MemoryLink link)
    {
        foreach (var (name, value) in events.ToList())
        {
            if (value is not JsonArray groups) continue;

            foreach (var group in groups.OfType<JsonObject>().ToList())
            {
                if (group[Key] is not JsonArray handlers) continue;

                var own = handlers.OfType<JsonObject>()
                    .Where(handler => link.IsOwn(MemoryJson.Text(handler["command"])))
                    .ToList();
                foreach (var handler in own) handlers.Remove(handler);
                if (own.Count > 0 && handlers.Count == 0) groups.Remove(group);
            }

            if (groups.Count == 0) events.Remove(name);
        }
    }
}
