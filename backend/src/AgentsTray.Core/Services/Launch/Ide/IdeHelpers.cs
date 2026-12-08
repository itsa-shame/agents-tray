using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     The tray's helpers in the IDEs (docs/protocol/ide-helpers.md): the VS Code extension and the JetBrains plugin,
///     the version this build carries, and whether an IDE has it.
/// </summary>
public static partial class IdeHelpers
{
    /// <summary>The extension's identifier: publisher.name of helpers/vscode/package.json.</summary>
    public const string VsCodeExtensionId = "agentstray.agents-tray-launcher";

    /// <summary>The plugin's id in helpers/jetbrains/src/META-INF/plugin.xml.</summary>
    public const string JetBrainsPluginId = "app.agentstray.launcher";

    /// <summary>The plugin's folder in an IDE's plugins folder, and its jar's name there.</summary>
    public const string JetBrainsPluginName = "agents-tray-launcher";

    /// <summary>The version of both helpers this build carries (a test keeps the helpers' own files in step).</summary>
    public const string Version = "1.0.0";

    /// <summary>The plugin's jar in an IDE's plugins folder.</summary>
    public static string JetBrainsJar(string pluginsFolder)
    {
        return Path.Combine(pluginsFolder, JetBrainsPluginName, "lib", JetBrainsPluginName + ".jar");
    }

    /// <summary>Whether a VS Code build has the extension: its folders in the build's extensions folder, those VS Code marked as removed aside.</summary>
    public static LaunchHelperState VsCodeState(string extensionsFolder)
    {
        var prefix = VsCodeExtensionId + "-";
        var removed = Obsolete(extensionsFolder);
        var newest = Folders(extensionsFolder)
            .Select(Path.GetFileName)
            .Where(name => name is not null && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                           !removed.Contains(name))
            .Select(name => SemanticVersion.Parse(name![prefix.Length..]))
            .OfType<SemanticVersion>()
            .Max();
        return StateOf(newest);
    }

    /// <summary>Whether a JetBrains IDE has the plugin: its jar in the IDE's plugins folder, by the version in its plugin.xml.</summary>
    public static LaunchHelperState JetBrainsState(string pluginsFolder)
    {
        var jar = JetBrainsJar(pluginsFolder);
        if (!File.Exists(jar)) return LaunchHelperState.Missing;

        try
        {
            using var archive = ZipFile.OpenRead(jar);
            using var reader = new StreamReader(archive.GetEntry("META-INF/plugin.xml")?.Open() ?? Stream.Null);
            var match = PluginVersion().Match(reader.ReadToEnd());
            return StateOf(match.Success ? SemanticVersion.Parse(match.Groups[1].Value) : null, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return LaunchHelperState.Outdated;
        }
    }

    private static LaunchHelperState StateOf(SemanticVersion? installed, bool present = false)
    {
        if (installed is null) return present ? LaunchHelperState.Outdated : LaunchHelperState.Missing;

        return installed.CompareTo(SemanticVersion.Parse(Version)) >= 0
            ? LaunchHelperState.Installed
            : LaunchHelperState.Outdated;
    }

    /// <summary>The folders VS Code removed but has not deleted yet (its .obsolete file: a JSON object by folder name).</summary>
    private static HashSet<string> Obsolete(string extensionsFolder)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(extensionsFolder, ".obsolete")));
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.EnumerateObject().Select(property => property.Name)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase)
                : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private static IEnumerable<string> Folders(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetDirectories(folder) : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    [GeneratedRegex(@"<version>\s*([^<\s]+)\s*</version>")]
    private static partial Regex PluginVersion();
}
