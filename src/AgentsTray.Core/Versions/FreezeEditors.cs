using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AgentsTray.Core.Versions;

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

/// <summary>
///     Codex's update check in a config.toml: the top-level <c>check_for_update_on_startup = false</c> (documented for
///     centrally managed updates). Edited line by line, so comments, order and the rest of the file stay as they were.
/// </summary>
public static partial class CodexUpdateConfig
{
    public const string Key = "check_for_update_on_startup";

    public static bool IsFrozen(string? toml)
    {
        return TopLevel(Lines(toml ?? "")).Any(line =>
            KeyLine().Match(line.Text) is { Success: true } match && match.Groups[1].Value == "false");
    }

    public static string With(string? toml, bool frozen)
    {
        var lines = Lines(toml ?? "");
        var existing = TopLevel(lines).Where(line => KeyLine().IsMatch(line.Text)).Select(line => line.Index)
            .ToHashSet();
        var newline = lines.Select(line => line.Ending).FirstOrDefault(ending => ending.Length > 0) ?? "\n";
        var kept = lines.Where(line => !existing.Contains(line.Index) || frozen).ToList();
        if (!frozen) return string.Concat(kept.Select(line => line.Text + line.Ending));

        var replaced = kept.Select(line => existing.Contains(line.Index) ? line with { Text = $"{Key} = false" } : line)
            .ToList();
        if (existing.Count > 0) return string.Concat(replaced.Select(line => line.Text + line.Ending));

        var firstTable = replaced.FindIndex(line => IsTableHeader(line.Text));
        var entry = new Line(-1, $"{Key} = false", newline);
        if (firstTable < 0 && replaced.Count > 0 && replaced[^1].Ending.Length == 0)
            replaced[^1] = replaced[^1] with { Ending = newline };

        replaced.Insert(firstTable < 0 ? replaced.Count : firstTable, entry);
        return string.Concat(replaced.Select(line => line.Text + line.Ending));
    }

    private static List<Line> Lines(string text)
    {
        var lines = new List<Line>();
        var start = 0;
        while (start < text.Length)
        {
            var end = text.IndexOf('\n', start);
            if (end < 0)
            {
                lines.Add(new Line(lines.Count, text[start..], ""));
                break;
            }

            var crlf = end > start && text[end - 1] == '\r';
            lines.Add(new Line(lines.Count, text[start..(crlf ? end - 1 : end)], crlf ? "\r\n" : "\n"));
            start = end + 1;
        }

        return lines;
    }

    private static IEnumerable<Line> TopLevel(IEnumerable<Line> lines)
    {
        return lines.TakeWhile(line => !IsTableHeader(line.Text));
    }

    private static bool IsTableHeader(string text)
    {
        return text.TrimStart().StartsWith('[');
    }

    [GeneratedRegex(@"^\s*check_for_update_on_startup\s*=\s*(true|false)\b")]
    private static partial Regex KeyLine();

    private sealed record Line(int Index, string Text, string Ending);
}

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

/// <summary>JSON settings edited as a tree, written indented with the characters as they are.</summary>
internal static class JsonEdit
{
    private static readonly JsonSerializerOptions Options = new()
        { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static JsonObject Object(string? json, string fileName)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];

        try
        {
            return JsonNode.Parse(json) as JsonObject ?? throw new FormatException($"{fileName} is not a JSON object.");
        }
        catch (JsonException error)
        {
            throw new FormatException($"{fileName} is not valid JSON.", error);
        }
    }

    public static string Write(JsonObject root)
    {
        return root.ToJsonString(Options);
    }
}