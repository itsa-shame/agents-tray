using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;

namespace AgentsToolkit.Protocol.Json;

/// <summary>
///     What the protocol leaves out of Domain's models, without attributes in Domain: the settings' stored servers and
///     folder mappings (<see cref="AppConfig.Machines" />, <see cref="AppConfig.FolderMappings" />). <c>machines.list</c>
///     carries the machines; the folder mappings, with the refs each exchange records, stay in the backend, so
///     <c>state.changed</c> neither repeats nor carries them. Nor do the tokens' texts
///     (<see cref="AppConfig.AgentTokenSecrets" />) leave it but by <c>settings.agentToken</c>, and what a server was told
///     its agents may do is that server's own. They are never written, and a value sent anyway is skipped
///     when read (the config then has none). The properties stay in the metadata, since removing them would unbind the
///     record's constructor; they are switched off instead.
/// </summary>
public static class WireOmissions
{
    /// <summary>The JSON names of what <see cref="AppConfig" /> keeps off the wire, with the converter that skips each.</summary>
    private static readonly IReadOnlyDictionary<string, JsonConverter> AppConfigLeftOut =
        new Dictionary<string, JsonConverter>(StringComparer.Ordinal)
        {
            [JsonNamingPolicy.CamelCase.ConvertName(nameof(AppConfig.Machines))] = new Skipped<StoredMachines>(),
            [JsonNamingPolicy.CamelCase.ConvertName(nameof(AppConfig.FolderMappings))] = new Skipped<FolderMappings>(),
            [JsonNamingPolicy.CamelCase.ConvertName(nameof(AppConfig.AgentTokenSecrets))] = new Skipped<AgentTokenSecrets>(),
            [JsonNamingPolicy.CamelCase.ConvertName(nameof(AppConfig.AgentSessions))] = new Skipped<AgentSessions>()
        };

    public static void Apply(JsonTypeInfo info)
    {
        if (info.Type != typeof(AppConfig)) return;

        foreach (var property in info.Properties)
        {
            if (!AppConfigLeftOut.TryGetValue(property.Name, out var skipped)) continue;

            property.ShouldSerialize = static (_, _) => false;
            property.CustomConverter = skipped;
        }
    }

    /// <summary>Reads past the value and gives none (the model's own default then applies); never writes one.</summary>
    private sealed class Skipped<T> : JsonConverter<T> where T : class
    {
        public override bool HandleNull => true;

        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            reader.Skip();
            return null;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WriteNullValue();
        }
    }
}
