using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Core.Services.ServerSetup.Records;

/// <summary>
///     The install record on a server (<c>/var/lib/agents-toolkit-remote/install.json</c>, written by lib.sh's
///     <c>at_record_save</c>): which tray install owns the server part, its build, whether a setup is under way, the
///     packages it added and whether it created the service user and set linger. Read from the probe's
///     <c>agents-toolkit-record:</c> lines.
/// </summary>
/// <param name="Owner">The owning tray install's id (32 hex digits).</param>
/// <param name="Build">The build its <c>current</c> named when last recorded; empty while the first setup runs.</param>
/// <param name="State"><c>installing</c> (a setup under way or cut short) or <c>installed</c>.</param>
public sealed partial record InstallRecord(
    string Owner,
    string Build,
    string State,
    IReadOnlyList<string> PackagesAdded,
    bool UserCreated,
    bool LingerSet)
{
    public const string Installing = "installing";

    public const string Installed = "installed";

    /// <summary>The record from its JSON text; null when it does not read as one the scripts write.</summary>
    public static InstallRecord? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;

            var owner = Text(root, "owner");
            if (owner is null || !OwnerPattern().IsMatch(owner)) return null;

            var packages = root.TryGetProperty("packagesAdded", out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray().Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : null)
                    .ToList()
                : null;
            if (packages is null || packages.Any(name => name is null || !PackagePattern().IsMatch(name))) return null;

            return new InstallRecord(owner, Text(root, "build") ?? "", Text(root, "state") ?? "", packages!,
                Flag(root, "userCreated"), Flag(root, "lingerSet"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static bool Flag(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    }

    [GeneratedRegex(@"\A[0-9a-f]{32}\z")]
    private static partial Regex OwnerPattern();

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9.+-]{0,99}\z")]
    private static partial Regex PackagePattern();
}
