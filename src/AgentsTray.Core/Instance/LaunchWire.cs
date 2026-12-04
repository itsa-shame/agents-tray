using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using AgentsTray.Core.IO;
using AgentsTray.Domain;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Instance;

/// <summary>
///     The JSON of a <c>launch</c> request (<see cref="InstanceProtocol" />), on one line each way. The question:
///     <c>{"agent": "codex", "account": "work", "config": "plan" | null}</c>. The answer:
///     <c>
///         {"status": "ok", "pref": {"install", "pinned"}, "account": {"id", "agent", "name", "main", "token",
///         "created"} | null, "configs": [{"id", "name", "args": [{"flag", "value"}], "env": [{"name", "value"}]}] | null}
///     </c>
///     or <c>{"status": "unavailable"}</c> while the app is starting. The token is the protected one, as stored. The
///     values are read the way the database rows are (an install that is not a full path reads as none, a subscription
///     or configuration that fails the checks as missing), so the answer is what the CLI would have read itself. An
///     answer of another shape, or about another subscription than the one asked for, is not used.
/// </summary>
internal static class LaunchWire
{
    private const string Ok = "ok";
    private const string Unavailable = "unavailable";

    public static string Encode(LaunchQuery query)
    {
        return Write(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("agent", AgentKinds.Code(query.Agent));
            writer.WriteString("account", query.AccountId);
            writer.WriteString("config", query.ConfigId);
            writer.WriteEndObject();
        });
    }

    public static LaunchQuery? DecodeQuery(string json)
    {
        using var document = JsonRead.TryParse(json);
        if (document?.RootElement is not { } root || !root.IsObject()) return null;

        var config = NullableString(root, "config", out var configOk);
        return AgentKinds.Parse(root.Str("agent")) is { } agent && root.Str("account") is { } account &&
               Ids.IsAccountId(account) && configOk && (config is null || LaunchConfigs.IsId(config))
            ? new LaunchQuery(agent, account, config)
            : null;
    }

    /// <param name="settings">Null: the app cannot answer yet.</param>
    public static string Encode(LaunchSettings? settings)
    {
        return Write(writer =>
        {
            writer.WriteStartObject();
            writer.WriteString("status", settings is null ? Unavailable : Ok);
            if (settings is not null)
            {
                writer.WriteStartObject("pref");
                writer.WriteString("install", settings.Pref.Install);
                writer.WriteString("pinned", settings.Pref.Pinned);
                writer.WriteEndObject();
                writer.WritePropertyName("account");
                WriteAccount(writer, settings.Account);
                writer.WritePropertyName("configs");
                WriteConfigs(writer, settings.Configs);
            }

            writer.WriteEndObject();
        });
    }

    /// <summary>The settings in an answer to <paramref name="query" />, or why there are none.</summary>
    public static LaunchAnswer DecodeAnswer(string json, LaunchQuery query)
    {
        // An app of an earlier version closes the connection without a word.
        if (json.Length == 0) return LaunchAnswer.None;

        using var document = JsonRead.TryParse(json);
        if (document?.RootElement is not { } root || !root.IsObject()) return LaunchAnswer.Bad("not a JSON object");

        switch (root.Str("status"))
        {
            case Unavailable:
                return LaunchAnswer.None;
            case Ok:
                break;
            default:
                return LaunchAnswer.Bad("no status");
        }

        if (root.Obj("pref") is not { } pref || !TryReadPref(pref, out var versionPref))
            return LaunchAnswer.Bad("the install");

        if (!TryReadAccount(root, out var account) || (account is not null && account.Id != query.AccountId))
            return LaunchAnswer.Bad("the subscription");

        if (!TryReadConfigs(root, out var configs) || (configs is null) != (query.ConfigId is null))
            return LaunchAnswer.Bad("the configurations");

        return new LaunchAnswer(new LaunchSettings(versionPref, account, configs), null);
    }

    private static void WriteAccount(Utf8JsonWriter writer, Account? account)
    {
        if (account is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteString("id", account.Id);
        writer.WriteString("agent", AgentKinds.Code(account.Agent));
        writer.WriteString("name", account.Name);
        writer.WriteBoolean("main", account.IsMain);
        writer.WriteString("token", account.ProtectedToken);
        writer.WriteString("created", account.CreatedAt.ToString("O", CultureInfo.InvariantCulture));
        writer.WriteEndObject();
    }

    private static void WriteConfigs(Utf8JsonWriter writer, IReadOnlyList<LaunchConfig>? configs)
    {
        if (configs is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartArray();
        foreach (var config in configs)
        {
            writer.WriteStartObject();
            writer.WriteString("id", config.Id);
            writer.WriteString("name", config.Name);
            writer.WriteStartArray("args");
            foreach (var argument in config.Arguments)
            {
                writer.WriteStartObject();
                writer.WriteString("flag", argument.Flag);
                writer.WriteString("value", argument.Value);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("env");
            foreach (var variable in config.Environment)
            {
                writer.WriteStartObject();
                writer.WriteString("name", variable.Name);
                writer.WriteString("value", variable.Value);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>As agent_versions is read: an install that is not a full path, or a bad version, reads as none.</summary>
    private static bool TryReadPref(JsonElement pref, out AgentVersionPref value)
    {
        var install = NullableString(pref, "install", out var installOk);
        var pinned = NullableString(pref, "pinned", out var pinnedOk);
        value = new AgentVersionPref(ValueChecks.FullPath(install), SemanticVersion.Parse(pinned)?.ToString());
        return installOk && pinnedOk;
    }

    /// <summary>As accounts is read: one without a valid id, a known agent and a name of a valid length is missing.</summary>
    private static bool TryReadAccount(JsonElement root, out Account? account)
    {
        account = null;
        if (!root.TryGetProperty("account", out var element)) return false;
        if (element.ValueKind == JsonValueKind.Null) return true;
        if (!element.IsObject()) return false;

        var id = element.Str("id");
        var token = NullableString(element, "token", out var tokenOk);
        if (Ids.IsAccountId(id) && AgentKinds.Parse(element.Str("agent")) is { } agent &&
            ValueChecks.Trimmed(element.Str("name"), AccountOps.MaxNameLength) is { } name &&
            element.Bool("main") is { } isMain && tokenOk &&
            DateTimeOffset.TryParseExact(element.Str("created"), "O", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var created))
            account = new Account(id!, name, isMain, token, created) { Agent = agent };

        return true;
    }

    /// <summary>
    ///     As launch_configs is read: at most an agent's limit with unique ids; one without a valid id or a name is
    ///     skipped, a long name is cut, a flag or variable without a name is dropped.
    /// </summary>
    private static bool TryReadConfigs(JsonElement root, out IReadOnlyList<LaunchConfig>? configs)
    {
        configs = null;
        if (!root.TryGetProperty("configs", out var element)) return false;
        if (element.ValueKind == JsonValueKind.Null) return true;
        if (element.ValueKind != JsonValueKind.Array) return false;

        configs = element.EnumerateArray()
            .Select(ReadConfig)
            .OfType<LaunchConfig>()
            .DistinctBy(config => config.Id)
            .Take(AgentLaunchConfigs.MaxItems)
            .ToList();
        return true;
    }

    private static LaunchConfig? ReadConfig(JsonElement item)
    {
        var id = item.Str("id");
        if (!LaunchConfigs.IsId(id) || ValueChecks.Cut(item.Str("name"), LaunchConfig.MaxNameLength) is not { } name)
            return null;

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
        return new LaunchConfig(id!, name, arguments, environment);
    }

    private static IEnumerable<JsonElement> Array(JsonElement item, string name)
    {
        return item.IsObject() && item.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray()
            : [];
    }

    /// <summary>A string or null; <paramref name="ok" /> is false when the property is missing or something else.</summary>
    private static string? NullableString(JsonElement element, string name, out bool ok)
    {
        ok = false;
        if (!element.IsObject() || !element.TryGetProperty(name, out var value)) return null;

        ok = value.ValueKind is JsonValueKind.String or JsonValueKind.Null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static string Write(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}

/// <summary>A decoded answer: the settings, or none, with the reason when it was not a usable answer.</summary>
/// <param name="Problem">Null when the app answered, and when it does not answer (starting, an earlier version).</param>
internal sealed record LaunchAnswer(LaunchSettings? Settings, string? Problem)
{
    public static readonly LaunchAnswer None = new(null, null);

    public static LaunchAnswer Bad(string problem)
    {
        return new LaunchAnswer(null, problem);
    }
}
