using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Storage.Servers;

/// <summary>
///     The install record in the form the server's scripts write it (lib.sh's <c>at_record_save</c>: one key a line),
///     which the probe prints line by line as <c>agents-toolkit-record: …</c> and the tray reads back; and a record a scenario
///     describes (<c>existing</c>), whose owner <c>self</c> is this tray install's own id.
/// </summary>
public static class InstallRecordText
{
    /// <summary>A scenario's owner standing for this tray install's id (read from its data folder).</summary>
    public const string SelfOwner = "self";

    /// <summary>An owner no tray install has: what a record of another install names.</summary>
    public const string ForeignOwner = "0123456789abcdef0123456789abcdef";

    public static IReadOnlyList<string> Lines(InstallRecordState record)
    {
        var packages = string.Join(", ", record.PackagesAdded.Select(name => $"\"{name}\""));
        return
        [
            "{",
            "  \"version\": 1,",
            $"  \"owner\": \"{record.Owner}\",",
            $"  \"build\": \"{record.Build}\",",
            $"  \"state\": \"{record.State}\",",
            $"  \"packagesAdded\": [{packages}],",
            $"  \"userCreated\": {Bool(record.UserCreated)},",
            $"  \"lingerSet\": {Bool(record.LingerSet)},",
            $"  \"updatedAt\": \"{record.UpdatedAt}\"",
            "}"
        ];
    }

    /// <param name="selfOwner">This tray install's id, for an owner of <see cref="SelfOwner" />.</param>
    public static InstallRecordState FromScenario(JsonObject existing, string selfOwner)
    {
        var owner = Text(existing, "owner") ?? SelfOwner;
        return new InstallRecordState(owner == SelfOwner ? selfOwner : owner)
        {
            Build = Text(existing, "build") ?? "",
            State = Text(existing, "state") ?? "installed",
            PackagesAdded = existing["packagesAdded"] is JsonArray packages
                ? packages.OfType<JsonValue>().Select(item => item.GetValue<string>()).ToList()
                : [],
            UserCreated = existing["userCreated"] is not JsonValue created || created.GetValueKind() == JsonValueKind.True,
            LingerSet = existing["lingerSet"] is JsonValue linger && linger.GetValueKind() == JsonValueKind.True,
            UpdatedAt = Now()
        };
    }

    public static string Now()
    {
        return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Bool(bool value)
    {
        return value ? "true" : "false";
    }

    private static string? Text(JsonObject json, string name)
    {
        return json[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
    }
}
