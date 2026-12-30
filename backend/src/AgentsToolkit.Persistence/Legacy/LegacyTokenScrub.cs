using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Persistence.Legacy;

/// <summary>
///     Takes the encrypted setup tokens (<c>protectedToken</c>) out of accounts.json as an earlier version left it: the
///     file the import renamed (<c>accounts.json.imported</c>, kept for a way back) and one the rename could not move.
///     The rest of the file stays. A file without tokens is not written; one that does not parse is left and logged, and
///     the start goes on.
/// </summary>
internal static class LegacyTokenScrub
{
    private const string TokenProperty = "protectedToken";

    public static void Run(AppPaths paths, ILogger logger)
    {
        foreach (var file in new[] { paths.AccountsFile, paths.AccountsFile + JsonImport.ImportedSuffix })
            Scrub(file, logger);
    }

    private static void Scrub(string file, ILogger logger)
    {
        try
        {
            if (!File.Exists(file)) return;

            var text = File.ReadAllText(file);
            if (!text.Contains(TokenProperty, StringComparison.OrdinalIgnoreCase)) return;

            var node = JsonNode.Parse(text);
            if (node is null || !RemoveTokens(node)) return;

            Replace(file, node.ToJsonString(JsonOptions.Indented));
            logger.LogInformation("settings: removed the setup tokens from {File}", Path.GetFileName(file));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(error, "settings: could not remove the setup tokens from {File}", Path.GetFileName(file));
        }
    }

    /// <returns>Whether a token was found (anywhere in the file, in any case of the name).</returns>
    private static bool RemoveTokens(JsonNode node)
    {
        var removed = false;
        switch (node)
        {
            case JsonObject item:
                foreach (var name in item.Select(property => property.Key).ToList())
                    if (string.Equals(name, TokenProperty, StringComparison.OrdinalIgnoreCase))
                        removed |= item.Remove(name);
                foreach (var (_, child) in item)
                    if (child is not null)
                        removed |= RemoveTokens(child);
                break;
            case JsonArray items:
                foreach (var child in items)
                    if (child is not null)
                        removed |= RemoveTokens(child);
                break;
        }

        return removed;
    }

    /// <summary>Written beside the file, then moved over it: a crash leaves the old file or the new one.</summary>
    private static void Replace(string file, string text)
    {
        var temporary = file + ".tmp";
        File.WriteAllText(temporary, text);
        File.Move(temporary, file, true);
    }
}
