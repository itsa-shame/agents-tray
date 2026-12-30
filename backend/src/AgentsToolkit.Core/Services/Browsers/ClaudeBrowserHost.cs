using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Browsers;

/// <summary>
///     Claude Code's native messaging host for Claude in Chrome (<see cref="HostName" />): one manifest per OS user and
///     browser, which every session started with the browser tools points at the wrapper in its own configuration
///     folder (<c>&lt;folder&gt;/chrome/chrome-native-host</c>, the same command in each). When a subscription's folder is
///     deleted while a manifest points into it, the manifest is pointed at the main folder's wrapper, so the browser does
///     not launch a missing file until the next session rewrites it.
/// </summary>
public static class ClaudeBrowserHost
{
    public const string HostName = "com.anthropic.claude_code_browser_extension";

    /// <summary>
    ///     Where the manifests are: Windows keeps one file (the registry names it for every browser); macOS and Linux one
    ///     in each browser's NativeMessagingHosts folder.
    /// </summary>
    public static IReadOnlyList<string> Manifests(HostOs os, Machine machine, string? xdgConfigHome)
    {
        var file = HostName + ".json";
        string[][] browsers = os == HostOs.MacOS
            ? [["Google", "Chrome"], ["Microsoft Edge"], ["Chromium"], ["BraveSoftware", "Brave-Browser"]]
            : [["google-chrome"], ["microsoft-edge"], ["chromium"], ["BraveSoftware", "Brave-Browser"]];
        var root = os == HostOs.MacOS
            ? Path.Combine(machine.Home, "Library", "Application Support")
            : !string.IsNullOrWhiteSpace(xdgConfigHome) && Path.IsPathRooted(xdgConfigHome)
                ? xdgConfigHome
                : Path.Combine(machine.Home, ".config");
        return os == HostOs.Windows
            ? [Path.Combine(machine.AppData, "Claude Code", "ChromeNativeHost", file)]
            : browsers.Select(parts => Path.Combine([root, .. parts, "NativeMessagingHosts", file])).ToList();
    }

    /// <summary>The wrapper Claude Code writes into a configuration folder for the host.</summary>
    public static string Wrapper(HostOs os, string configDir)
    {
        return Path.Combine(configDir, "chrome", os == HostOs.Windows ? "chrome-native-host.bat" : "chrome-native-host");
    }

    /// <summary>
    ///     Points every manifest whose program is inside <paramref name="removedFolder" /> at <paramref name="mainWrapper" />,
    ///     when that exists; a manifest that is missing, unreadable or points elsewhere is left alone.
    /// </summary>
    /// <returns>The manifests changed.</returns>
    public static IReadOnlyList<string> RepointFrom(IEnumerable<string> manifests, string removedFolder,
        string mainWrapper)
    {
        if (!File.Exists(mainWrapper)) return [];

        var prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(removedFolder)) + Path.DirectorySeparatorChar;
        var changed = new List<string>();
        foreach (var manifest in manifests)
            if (Repoint(manifest, prefix, mainWrapper))
                changed.Add(manifest);

        return changed;
    }

    private static bool Repoint(string manifest, string prefix, string mainWrapper)
    {
        try
        {
            if (!File.Exists(manifest)) return false;

            if (JsonNode.Parse(File.ReadAllText(manifest)) is not JsonObject host ||
                host["path"]?.GetValueKind() != JsonValueKind.String ||
                !Path.GetFullPath(host["path"]!.GetValue<string>())
                    .StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            host["path"] = mainWrapper;
            SharedFile.WriteAllTextAtomic(manifest, host.ToJsonString(JsonOptions.Indented));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
                                          or ArgumentException)
        {
            return false;
        }
    }
}
