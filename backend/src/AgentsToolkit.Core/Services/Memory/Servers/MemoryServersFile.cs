using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.Memory.Servers;

/// <summary>
///     What this computer remembers of each server's link to its store (<c>&lt;data&gt;/memory/servers.json</c>): the
///     loopback port the forward listens on there, and the id of the key issued to it. Never a key: the secret is kept
///     only on its server.
/// </summary>
public sealed class MemoryServersFile(string file)
{
    /// <summary>The servers the file knows.</summary>
    public IReadOnlyList<string> Ids
    {
        get
        {
            lock (_gate)
            {
                return Read().Select(pair => pair.Key).ToList();
            }
        }
    }

    public const string FileName = "servers.json";

    /// <summary>The ports a forward listens on: above the well-known services, below the ports a system hands out.</summary>
    private const int FirstPort = 20_000;

    private const int LastPort = 32_000;
    private const string PortKey = "port";
    private const string CredentialKey = "credentialId";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    private readonly Lock _gate = new();

    /// <summary>The server's port, the same on every link; picked when it has none yet.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public int PortOf(string serverId)
    {
        lock (_gate)
        {
            var root = Read();
            if (Number(root[serverId]?[PortKey]) is { } port) return port;

            return Set(root, serverId, PortKey, RandomNumberGenerator.GetInt32(FirstPort, LastPort + 1));
        }
    }

    /// <summary>Another port for the server (the one it had is taken there): the next link uses it.</summary>
    public int NextPortOf(string serverId)
    {
        lock (_gate)
        {
            var root = Read();
            var taken = Number(root[serverId]?[PortKey]);
            int port;
            do
            {
                port = RandomNumberGenerator.GetInt32(FirstPort, LastPort + 1);
            } while (port == taken);

            return Set(root, serverId, PortKey, port);
        }
    }

    /// <summary>The id of the key the server holds; null when none was issued.</summary>
    public string? CredentialOf(string serverId)
    {
        lock (_gate)
        {
            return Read()[serverId]?[CredentialKey] is JsonValue value && value.TryGetValue<string>(out var id) ? id : null;
        }
    }

    public void SetCredential(string serverId, string? credentialId)
    {
        lock (_gate)
        {
            var root = Read();
            if (root[serverId] is not JsonObject server)
            {
                server = [];
                root[serverId] = server;
            }

            if (credentialId is null) server.Remove(CredentialKey);
            else server[CredentialKey] = credentialId;
            Write(root);
        }
    }

    /// <summary>The server forgotten (its machine was removed).</summary>
    public void Remove(string serverId)
    {
        lock (_gate)
        {
            var root = Read();
            if (root.Remove(serverId)) Write(root);
        }
    }

    private int Set(JsonObject root, string serverId, string key, int value)
    {
        if (root[serverId] is not JsonObject server)
        {
            server = [];
            root[serverId] = server;
        }

        server[key] = value;
        Write(root);
        return value;
    }

    private static int? Number(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<int>(out var number) && number is > 0 and <= 65_535
            ? number
            : null;
    }

    /// <summary>The file's object; a file that is missing or not JSON starts empty (ports and ids are picked anew).</summary>
    private JsonObject Read()
    {
        try
        {
            return File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject root ? root : [];
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private void Write(JsonObject root)
    {
        SharedFile.WriteAllTextAtomic(file, root.ToJsonString(Indented));
    }
}
