using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>Reading an emulator's command line the way the agents take theirs.</summary>
public static class Arguments
{
    /// <summary>The value after <paramref name="name" /> (<c>--resume ID</c>) or in <c>--name=value</c> form.</summary>
    public static string? ValueAfter(IReadOnlyList<string> args, string name)
    {
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] == name && i + 1 < args.Count) return args[i + 1];
            if (args[i].StartsWith(name + "=", StringComparison.Ordinal)) return args[i][(name.Length + 1)..];
        }

        return null;
    }

    public static bool Has(IReadOnlyList<string> args, params string[] names)
    {
        return args.Any(names.Contains);
    }

    public static JsonArray ToJson(IReadOnlyList<string> args)
    {
        return new JsonArray(args.Select(arg => (JsonNode?)arg).ToArray());
    }
}
