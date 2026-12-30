using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Mutagen.Models;

namespace AgentsToolkit.Sandbox.Services.Mutagen;

/// <summary>
///     <c>sync list --template '{{ json . }}'</c> as Mutagen 0.18 prints it (its API models, the fields the tray reads:
///     Core's MutagenJson): identifier, name, labels, paused, status, lastError, successfulCycles, each side's connection,
///     scan and counts, the conflicts with each side's change at their root, the ignore paths.
/// </summary>
public static class MutagenListJson
{
    public static string Of(IEnumerable<SyncSession> sessions)
    {
        return new JsonArray(sessions.Select(Session).ToArray<JsonNode?>()).ToJsonString();
    }

    private static JsonObject Session(SyncSession session)
    {
        var json = new JsonObject
        {
            ["identifier"] = session.Identifier,
            ["name"] = session.Name,
            ["labels"] = new JsonObject(session.Labels.Select(pair => KeyValuePair.Create(pair.Key, (JsonNode?)pair.Value))),
            ["paused"] = session.Paused,
            ["status"] = session.Paused ? "disconnected" : session.Status,
            ["successfulCycles"] = session.SuccessfulCycles,
            ["alpha"] = Side(true, session.SuccessfulCycles > 0, session.AlphaFiles, session.AlphaSize),
            ["beta"] = Side(session.BetaConnected && !session.Paused, session.SuccessfulCycles > 0, session.BetaFiles, session.BetaSize),
            ["conflicts"] = new JsonArray(session.Conflicts.Select(Conflict).ToArray<JsonNode?>()),
            ["ignore"] = new JsonObject { ["paths"] = new JsonArray(session.Ignores.Select(path => (JsonNode?)path).ToArray()) }
        };
        if (session.LastError is { } error) json["lastError"] = error;
        return json;
    }

    private static JsonObject Side(bool connected, bool scanned, long files, long size)
    {
        var side = new JsonObject { ["connected"] = connected, ["scanned"] = scanned };
        if (scanned)
        {
            side["files"] = files;
            side["totalFileSize"] = size;
        }

        return side;
    }

    private static JsonObject Conflict(SyncConflict conflict)
    {
        return new JsonObject
        {
            ["root"] = conflict.Root,
            ["alphaChanges"] = new JsonArray(Change(conflict.Root, conflict.Ancestor, conflict.Alpha)),
            ["betaChanges"] = new JsonArray(Change(conflict.Root, conflict.Ancestor, conflict.Beta))
        };
    }

    private static JsonObject Change(string path, SyncEntry? old, SyncEntry? now)
    {
        var change = new JsonObject { ["path"] = path };
        if (old is not null) change["old"] = Entry(old);
        if (now is not null) change["new"] = Entry(now);
        return change;
    }

    private static JsonObject Entry(SyncEntry entry)
    {
        var json = new JsonObject { ["kind"] = entry.Kind };
        if (entry.Digest is { } digest) json["digest"] = digest;
        if (entry.Executable) json["executable"] = true;
        return json;
    }
}
