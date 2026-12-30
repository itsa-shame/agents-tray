using System.Text.Json;
using AgentsToolkit.Domain.Config.Browsers;

namespace AgentsToolkit.Core.Services.Browsers;

/// <summary>
///     A browser's profiles from its <c>Local State</c> (<c>profile.info_cache</c>: folder and name), in the browser's
///     own order (<c>profile.profiles_order</c>) when it keeps one, else <c>Default</c> first and the rest by folder.
///     The file is the browser's: it is only read.
/// </summary>
public static class BrowserProfileReader
{
    public const string LocalStateFile = "Local State";

    /// <summary>More profiles than this are not listed.</summary>
    private const int MaxProfiles = 100;

    /// <summary>The profiles; none when the file is missing or cannot be read.</summary>
    public static IReadOnlyList<BrowserProfileInfo> Read(string userDataDir)
    {
        try
        {
            var file = Path.Combine(userDataDir, LocalStateFile);
            if (!File.Exists(file)) return [];

            using var document = JsonDocument.Parse(File.ReadAllText(file));
            return Profiles(document.RootElement, userDataDir);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private static List<BrowserProfileInfo> Profiles(JsonElement root, string userDataDir)
    {
        if (!root.TryGetProperty("profile", out var profile) || profile.ValueKind != JsonValueKind.Object ||
            !profile.TryGetProperty("info_cache", out var cache) || cache.ValueKind != JsonValueKind.Object)
            return [];

        var names = cache.EnumerateObject()
            .Where(entry => BrowserProfile.IsFolder(entry.Name))
            .Take(MaxProfiles)
            .ToDictionary(entry => entry.Name, entry => NameOf(entry), StringComparer.Ordinal);
        return Ordered(profile, names.Keys)
            .Select(folder => new BrowserProfileInfo(folder, names[folder],
                Directory.Exists(Path.Combine(userDataDir, folder, "Extensions", BrowserLocations.ClaudeExtensionId))))
            .ToList();
    }

    private static IEnumerable<string> Ordered(JsonElement profile, IEnumerable<string> folders)
    {
        var known = folders.ToHashSet(StringComparer.Ordinal);
        var order = profile.TryGetProperty("profiles_order", out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString()!)
                .Where(known.Contains)
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : [];
        var rest = known.Except(order, StringComparer.Ordinal)
            .OrderBy(folder => folder == "Default" ? 0 : 1)
            .ThenBy(folder => folder.Length)
            .ThenBy(folder => folder, StringComparer.Ordinal);
        return order.Concat(rest);
    }

    private static string NameOf(JsonProperty entry)
    {
        return entry.Value.ValueKind == JsonValueKind.Object && entry.Value.TryGetProperty("name", out var name) &&
               name.ValueKind == JsonValueKind.String && name.GetString() is { Length: > 0 } text
            ? text.Trim()
            : entry.Name;
    }
}
