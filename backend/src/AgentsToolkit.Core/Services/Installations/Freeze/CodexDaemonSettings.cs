using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

/// <summary>
///     The Codex app-server daemon's own updater (<c>$CODEX_HOME/app-server-daemon/settings.json</c>,
///     <c>{"updater": {"autoUpdateEnabled": false}}</c>): it replaces the daemon package by itself every hour otherwise.
/// </summary>
public static class CodexDaemonSettings
{
    public static bool IsFrozen(string? json)
    {
        try
        {
            return JsonEdit.Object(json, "the Codex daemon's settings")["updater"] is JsonObject updater
                   && updater["autoUpdateEnabled"] is JsonValue value && value.TryGetValue<bool>(out var enabled) &&
                   !enabled;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static string With(string? json, bool frozen)
    {
        var root = JsonEdit.Object(json, "the Codex daemon's settings");
        var updater = root["updater"] as JsonObject;
        if (frozen)
        {
            updater ??= [];
            updater["autoUpdateEnabled"] = false;
            root["updater"] = updater;
        }
        else if (updater is not null)
        {
            updater.Remove("autoUpdateEnabled");
            if (updater.Count == 0) root.Remove("updater");
        }

        return JsonEdit.Write(root);
    }
}