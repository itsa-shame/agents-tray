using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Storage.Servers;

/// <summary>
///     <c>server.json</c> read into a <see cref="ServerScenario" />: camelCase keys as the harness writes them
///     (e2e/services/sandbox/server.ts), enums as their camelCase names; a key left out keeps its default.
/// </summary>
public static class ScenarioJson
{
    /// <exception cref="InvalidDataException">A value of the wrong kind.</exception>
    public static ServerScenario Scenario(JsonObject json)
    {
        var defaults = new ServerScenario();
        try
        {
            return new ServerScenario
            {
                Id = Text(json, "id") ?? defaults.Id,
                Address = Text(json, "address") ?? defaults.Address,
                Port = Int(json, "port") ?? defaults.Port,
                HostKey = json["hostKey"] is JsonObject key
                    ? new ScenarioHostKey(Text(key, "type") ?? "ssh-ed25519", Text(key, "base64") ?? "")
                    : defaults.HostKey,
                Connection = Enum(json, "connection", defaults.Connection),
                Logins = Objects(json, "logins").Select(Login).ToList(),
                Os = json["os"] is JsonObject os ? Os(os) : defaults.Os,
                MissingPackages = Strings(json, "missingPackages") ?? defaults.MissingPackages,
                Existing = json["existing"] as JsonObject,
                ServiceUserTaken = Bool(json, "serviceUserTaken"),
                Steps = json["steps"] is JsonObject steps
                    ? steps.Where(pair => pair.Value is JsonObject)
                        .ToDictionary(pair => pair.Key, pair => Step((JsonObject)pair.Value!), StringComparer.Ordinal)
                    : defaults.Steps,
                Build = Text(json, "build"),
                Backend = Enum(json, "backend", defaults.Backend),
                ServerPart = Text(json, "serverPart"),
                Git = Text(json, "git"),
                HoldSync = Bool(json, "holdSync"),
                KeepSessions = Bool(json, "keepSessions"),
                Agents = json["agents"] is JsonObject agents
                    ? agents.Where(pair => pair.Value is JsonValue)
                        .ToDictionary(pair => pair.Key, pair => pair.Value!.GetValue<string>(), StringComparer.Ordinal)
                    : defaults.Agents,
                Usage = json["usage"] as JsonObject,
                History = json["history"] as JsonArray
            };
        }
        catch (Exception error) when (error is InvalidOperationException or FormatException)
        {
            throw new InvalidDataException($"server.json: {error.Message}", error);
        }
    }

    private static ScenarioLogin Login(JsonObject login)
    {
        return new ScenarioLogin(Text(login, "user") ?? throw new InvalidDataException("server.json: a login without a user."))
        {
            Password = Text(login, "password"),
            Access = Enum(login, "access", RootAccessKind.SudoPassword),
            SudoRs = Bool(login, "sudoRs"),
            PasswordExpired = Bool(login, "passwordExpired"),
            Keys = Strings(login, "keys") ?? []
        };
    }

    private static ScenarioOs Os(JsonObject os)
    {
        var defaults = new ScenarioOs();
        return new ScenarioOs
        {
            Id = Text(os, "id") ?? defaults.Id,
            Version = Text(os, "version") ?? defaults.Version,
            Name = Text(os, "name") ?? defaults.Name,
            Machine = Text(os, "machine") ?? defaults.Machine,
            Glibc = Text(os, "glibc") ?? defaults.Glibc,
            FreeKb = os["freeKb"] is JsonValue free ? free.GetValue<long>() : defaults.FreeKb,
            Systemd = Bool(os, "systemd")
        };
    }

    private static ScenarioStep Step(JsonObject step)
    {
        return new ScenarioStep
        {
            FailExit = Int(step, "failExit"),
            FailRefused = Text(step, "failRefused"),
            FailError = Text(step, "failError"),
            CutTimes = Int(step, "cutTimes") ?? 0,
            DelayMs = Int(step, "delayMs") ?? 0
        };
    }

    private static string? Text(JsonObject json, string name)
    {
        return json[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
    }

    private static int? Int(JsonObject json, string name)
    {
        return json[name] is JsonValue value && value.GetValueKind() == JsonValueKind.Number ? value.GetValue<int>() : null;
    }

    private static bool Bool(JsonObject json, string name)
    {
        return json[name] is JsonValue value && value.GetValueKind() == JsonValueKind.True;
    }

    private static IReadOnlyList<string>? Strings(JsonObject json, string name)
    {
        return json[name] is JsonArray array
            ? array.OfType<JsonValue>().Where(item => item.GetValueKind() == JsonValueKind.String)
                .Select(item => item.GetValue<string>()).ToList()
            : null;
    }

    private static IEnumerable<JsonObject> Objects(JsonObject json, string name)
    {
        return json[name] is JsonArray array ? array.OfType<JsonObject>() : [];
    }

    private static T Enum<T>(JsonObject json, string name, T fallback) where T : struct, Enum
    {
        return Text(json, name) is { } text
            ? System.Enum.TryParse<T>(text, true, out var value)
                ? value
                : throw new InvalidDataException($"server.json: {name} cannot be '{text}'.")
            : fallback;
    }
}
