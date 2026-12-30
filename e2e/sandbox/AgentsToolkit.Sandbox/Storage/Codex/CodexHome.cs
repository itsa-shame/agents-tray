using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Sandbox.Storage.Codex;

/// <summary>Codex's folder: CODEX_HOME, else &lt;home&gt;/.codex, and what lives in it.</summary>
public sealed record CodexHome(string Folder)
{
    public string SessionsDir => Path.Combine(Folder, "sessions");

    public string SessionIndexFile => Path.Combine(Folder, "session_index.jsonl");

    public string AuthFile => Path.Combine(Folder, "auth.json");

    public string ConfigFile => Path.Combine(Folder, "config.toml");

    public string HistoryFile => Path.Combine(Folder, "history.jsonl");

    private static readonly Regex SettingLine =
        new("""^\s*(?<name>[A-Za-z0-9_]+)\s*=\s*(?:"(?<value>[^"]*)"|(?<value>[^\s"#]+))\s*(?:#.*)?$""");

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public static CodexHome For(string home)
    {
        var configured = Environment.GetEnvironmentVariable("CODEX_HOME");
        return new CodexHome(!string.IsNullOrEmpty(configured) && Path.IsPathFullyQualified(configured)
            ? configured
            : Path.Combine(home, ".codex"));
    }

    /// <summary>
    ///     A top-level setting of config.toml, a string (<c>chatgpt_base_url = "…"</c>) or a bare value
    ///     (<c>check_for_update_on_startup = false</c>); null when absent.
    /// </summary>
    public string? Setting(string name)
    {
        try
        {
            if (!File.Exists(ConfigFile)) return null;

            foreach (var line in File.ReadLines(ConfigFile))
            {
                if (line.TrimStart().StartsWith('[')) return null;

                var match = SettingLine.Match(line);
                if (match.Success && match.Groups["name"].Value == name) return match.Groups["value"].Value;
            }
        }
        catch (IOException)
        {
            // Unreadable config: the defaults apply.
        }

        return null;
    }

    /// <summary>Whether a <c>[section]</c> of config.toml sets <paramref name="name" /> to false.</summary>
    public bool IsOff(string section, string name)
    {
        try
        {
            if (!File.Exists(ConfigFile)) return false;

            var inSection = false;
            foreach (var line in File.ReadLines(ConfigFile))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith('[')) inSection = trimmed == $"[{section}]";
                else if (inSection && trimmed.Replace(" ", "") == $"{name}=false") return true;
            }
        }
        catch (IOException)
        {
            // Unreadable config: the defaults apply.
        }

        return false;
    }

    /// <summary>Whether <c>codex login</c> left a ChatGPT sign-in (tokens) rather than an API key.</summary>
    public bool SignedInWithChatGpt()
    {
        try
        {
            return File.Exists(AuthFile) && File.ReadAllText(AuthFile).Contains("\"tokens\"", StringComparison.Ordinal);
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    ///     <c>auth.json</c> as <c>codex login</c> leaves a ChatGPT sign-in: no API key, the tokens with the account id, the
    ///     time of the refresh.
    /// </summary>
    public void SaveChatGptLogin(string idToken, JsonNode? accessToken, JsonNode? refreshToken, string? accountId)
    {
        SharedFile.WriteAllTextAtomic(AuthFile, new JsonObject
        {
            ["OPENAI_API_KEY"] = null,
            ["tokens"] = new JsonObject
            {
                ["id_token"] = idToken,
                ["access_token"] = accessToken?.DeepClone(),
                ["refresh_token"] = refreshToken?.DeepClone(),
                ["account_id"] = accountId
            },
            ["last_refresh"] = DateTimeOffset.UtcNow.ToString("O")
        }.ToJsonString(Indented));
    }
}
