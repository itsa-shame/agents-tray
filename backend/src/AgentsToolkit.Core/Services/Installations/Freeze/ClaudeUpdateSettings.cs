using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

/// <summary>
///     Claude Code's updater switch in its settings.json: <c>env.DISABLE_AUTOUPDATER = "1"</c>, the documented way to stop
///     background updates (native and npm installs) that still lets <c>claude install &lt;version&gt;</c> switch versions.
///     <c>DISABLE_UPDATES</c> also counts as frozen when read (it blocks <c>claude install</c> too, so the app never
///     writes it).
/// </summary>
public static class ClaudeUpdateSettings
{
    public const string Variable = "DISABLE_AUTOUPDATER";
    private const string Blocking = "DISABLE_UPDATES";

    public static bool IsFrozen(string? json)
    {
        try
        {
            return JsonEdit.Object(json, "Claude Code's settings file")["env"] is JsonObject env &&
                   (IsSet(env, Variable) || IsSet(env, Blocking));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static string With(string? json, bool frozen)
    {
        var root = JsonEdit.Object(json, "Claude Code's settings file");
        var env = root["env"] as JsonObject;
        if (frozen)
        {
            env ??= [];
            env[Variable] = "1";
            root["env"] = env;
        }
        else if (env is not null)
        {
            env.Remove(Variable);
            if (env.Count == 0) root.Remove("env");
        }

        return JsonEdit.Write(root);
    }

    /// <summary>An environment value Claude Code reads as on: anything but empty, <c>0</c> or <c>false</c>.</summary>
    public static bool IsTruthy(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Trim() is not ("0" or "false" or "False" or "FALSE" or "no");
    }

    private static bool IsSet(JsonObject env, string name)
    {
        return env[name] is JsonValue value && value.TryGetValue<string>(out var text) && IsTruthy(text);
    }
}