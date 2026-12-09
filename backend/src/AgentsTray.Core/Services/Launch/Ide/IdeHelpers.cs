using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     The tray's helpers in the IDEs (docs/protocol/ide-helpers.md): the VS Code extension and the JetBrains plugin
///     (plugins/vscode, plugins/jetbrains), the version this build carries, and whether an IDE has it.
/// </summary>
public static partial class IdeHelpers
{
    /// <summary>The extension's identifier: publisher.name of plugins/vscode/package.json.</summary>
    public const string VsCodeExtensionId = "agentstray.agents-tray-launcher";

    /// <summary>The plugin's id in plugins/jetbrains (its META-INF/plugin.xml).</summary>
    public const string JetBrainsPluginId = "app.agentstray.launcher";

    /// <summary>The plugin's folder in an IDE's plugins folder (the top folder of its ZIP).</summary>
    public const string JetBrainsPluginName = "agents-tray-launcher";

    /// <summary>The extension this install carries, in its plugins folder (BackendOptions.IdePlugins).</summary>
    public const string VsCodePackage = "agents-tray-launcher.vsix";

    /// <summary>The plugin's ZIP this install carries, in its plugins folder (BackendOptions.IdePlugins).</summary>
    public const string JetBrainsPackage = "agents-tray-launcher.zip";

    /// <summary>The Neovim plugin this install carries, a folder in its plugins folder (plugins/nvim's files).</summary>
    public const string NeovimPackage = "agents-tray-launcher.nvim";

    /// <summary>The Neovim plugin's folder in Neovim's start packages.</summary>
    public const string NeovimPluginName = "agents-tray-launcher";

    /// <summary>The file at the Neovim plugin's root that holds its version.</summary>
    public const string NeovimVersionFile = "VERSION";

    /// <summary>
    ///     The Neovim plugin's loader, in its <c>loader</c> folder: the tray puts a copy into <c>&lt;data&gt;/site/plugin</c>,
    ///     which plugin managers that leave Neovim's package folders out keep (lazy.nvim resets <c>packpath</c>).
    /// </summary>
    public const string NeovimLoaderFile = "agents-tray-launcher.lua";

    /// <summary>The loader's folder in the Neovim plugin.</summary>
    public const string NeovimLoaderFolder = "loader";

    /// <summary>The version of both plugins this build carries (a test keeps the plugins' own projects in step).</summary>
    public const string Version = "2.0.0";

    /// <summary>The plugin's folder in an IDE's plugins folder.</summary>
    public static string JetBrainsPluginFolder(string pluginsFolder)
    {
        return Path.Combine(pluginsFolder, JetBrainsPluginName);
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

    /// <summary>
    ///     Whether a JetBrains IDE has the plugin: the jar in its lib folder whose META-INF/plugin.xml names the plugin,
    ///     by the version there (the jar's own name carries a version too, so it is not looked up by name).
    /// </summary>
    public static LaunchHelperState JetBrainsState(string pluginsFolder)
    {
        var lib = Path.Combine(JetBrainsPluginFolder(pluginsFolder), "lib");
        var jars = Files(lib, "*.jar");
        if (jars.Count == 0) return LaunchHelperState.Missing;

        var versions = jars.Select(PluginVersionIn).ToList();
        return versions.OfType<SemanticVersion>().Max() is { } newest
            ? StateOf(newest)
            : LaunchHelperState.Outdated;
    }

    /// <summary>The version in a jar's META-INF/plugin.xml when that plugin.xml is the plugin's; null otherwise.</summary>
    private static SemanticVersion? PluginVersionIn(string jar)
    {
        try
        {
            using var archive = ZipFile.OpenRead(jar);
            if (archive.GetEntry("META-INF/plugin.xml") is not { } entry) return null;

            using var reader = new StreamReader(entry.Open());
            var xml = reader.ReadToEnd();
            if (!xml.Contains($"<id>{JetBrainsPluginId}</id>", StringComparison.Ordinal)) return null;

            var match = PluginVersion().Match(xml);
            return match.Success ? SemanticVersion.Parse(match.Groups[1].Value) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>
    ///     Where the plugin's loader goes for a plugin folder <c>&lt;data&gt;/site/pack/agents-tray/start/&lt;name&gt;</c>:
    ///     <c>&lt;data&gt;/site/plugin/agents-tray-launcher.lua</c>.
    /// </summary>
    public static string NeovimLoaderPath(string pluginFolder)
    {
        var site = Path.GetFullPath(Path.Combine(pluginFolder, "..", "..", "..", ".."));
        return Path.Combine(site, "plugin", NeovimLoaderFile);
    }

    /// <summary>
    ///     Whether Neovim has the plugin: its folder in the start packages, by the version in its VERSION file, and its
    ///     loader (without it a plugin manager like lazy.nvim never loads it: outdated, so the page offers the update).
    /// </summary>
    public static LaunchHelperState NeovimState(string pluginFolder)
    {
        var file = Path.Combine(pluginFolder, NeovimVersionFile);
        if (!File.Exists(file)) return LaunchHelperState.Missing;

        try
        {
            var state = SemanticVersion.Parse(File.ReadAllText(file).Trim()) is { } version
                ? StateOf(version)
                : LaunchHelperState.Outdated;
            return state == LaunchHelperState.Installed && !File.Exists(NeovimLoaderPath(pluginFolder))
                ? LaunchHelperState.Outdated
                : state;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return LaunchHelperState.Outdated;
        }
    }

    private static LaunchHelperState StateOf(SemanticVersion? installed)
    {
        if (installed is null) return LaunchHelperState.Missing;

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

    private static IReadOnlyList<string> Files(string folder, string pattern)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder, pattern) : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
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
