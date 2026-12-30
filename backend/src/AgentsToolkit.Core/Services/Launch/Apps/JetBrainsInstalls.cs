using System.Runtime.InteropServices;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>
///     JetBrains IDEs: every install folder that carries a product-info.json of JetBrains (Toolbox's and standalone
///     installs alike), one per product, the newest build.
/// </summary>
public static class JetBrainsInstalls
{
    public const string ProductInfo = "product-info.json";

    /// <summary>The installs found in <paramref name="homes" />, one per product: the newest build.</summary>
    public static IReadOnlyList<JetBrainsInstall> Find(HostOs os, IEnumerable<string> homes)
    {
        return homes.Select(home => Read(os, home))
            .OfType<JetBrainsInstall>()
            .GroupBy(install => install.Id)
            .Select(group => group.OrderByDescending(install => BuildKey(install.Build)).First())
            .OrderBy(install => install.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>The folders an install may be in: Toolbox's, the installers' defaults, app bundles.</summary>
    public static IEnumerable<string> CandidateHomes(HostOs os, Machine machine)
    {
        return os switch
        {
            HostOs.Windows => Children(Path.Combine(machine.LocalAppData, "Programs"))
                .Concat(Children(Path.Combine(machine.ProgramFiles, "JetBrains")))
                .Concat(ToolboxChannels(Path.Combine(machine.LocalAppData, "JetBrains", "Toolbox", "apps"))),
            HostOs.MacOS => Children(Path.Combine(machine.SystemRoot, "Applications"))
                .Concat(Children(Path.Combine(machine.Home, "Applications")))
                .Concat(Children(Path.Combine(machine.Home, "Applications", "JetBrains Toolbox")))
                .Where(folder => folder.EndsWith(".app", StringComparison.OrdinalIgnoreCase)),
            _ => ToolboxChannels(Path.Combine(machine.Home, ".local", "share", "JetBrains", "Toolbox", "apps"))
                .Concat(Children(Path.Combine(machine.Home, ".local", "share", "JetBrains", "Toolbox", "apps")))
                .Concat(Children(Path.Combine(machine.SystemRoot, "opt")))
                .Concat(Children(Path.Combine(machine.SystemRoot, "snap")).Select(snap => Path.Combine(snap, "current")))
        };
    }

    /// <summary>Where the IDE loads plugins from (JetBrains' default per OS; an <c>idea.plugins.path</c> of the user's is not read).</summary>
    public static string PluginsFolder(HostOs os, Machine machine, string dataDirectoryName)
    {
        return os switch
        {
            HostOs.Windows => Path.Combine(machine.AppData, "JetBrains", dataDirectoryName, "plugins"),
            HostOs.MacOS => Path.Combine(machine.Home, "Library", "Application Support", "JetBrains",
                dataDirectoryName, "plugins"),
            _ => Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data
                ? data
                : Path.Combine(machine.Home, ".local", "share"), "JetBrains", dataDirectoryName)
        };
    }

    /// <summary>The install in <paramref name="home" />; null when it is not one of JetBrains or its file cannot be read.</summary>
    public static JetBrainsInstall? Read(HostOs os, string home)
    {
        var resources = os == HostOs.MacOS ? Path.Combine(home, "Contents", "Resources") : home;
        string text;
        try
        {
            text = File.ReadAllText(Path.Combine(resources, ProductInfo));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        using var document = JsonRead.TryParse(text);
        return document?.RootElement is { } root && root.IsObject() ? Parse(os, home, resources, root) : null;
    }

    private static JetBrainsInstall? Parse(HostOs os, string home, string resources, JsonElement root)
    {
        if (root.Str("productVendor") != "JetBrains") return null;

        var id = LaunchAppIds.JetBrains(root.Str("productCode"));
        var name = root.Str("name");
        var version = root.Str("version") ?? "";
        var dataDirectory = root.Str("dataDirectoryName");
        var launcher = LauncherOf(os, root);
        if (id is null || name is null || dataDirectory is not { Length: > 0 } || launcher is null) return null;

        var icon = root.Str("svgIconPath") is { Length: > 0 } svg ? Path.GetFullPath(Path.Combine(resources, svg)) : null;
        var release = string.Join('.', version.Split('.').Take(2));
        return new JetBrainsInstall(id, release.Length > 0 && !name.Contains(release) ? $"{name} {release}" : name,
            version, root.Str("buildNumber") ?? "", home, Path.GetFullPath(Path.Combine(resources, launcher)),
            icon is not null && File.Exists(icon) ? icon : null, dataDirectory);
    }

    /// <summary>The launcher of this OS, of this machine's architecture when the file lists several.</summary>
    private static string? LauncherOf(HostOs os, JsonElement root)
    {
        if (!root.TryGetProperty("launch", out var launches) || launches.ValueKind != JsonValueKind.Array) return null;

        var osName = os switch { HostOs.Windows => "Windows", HostOs.MacOS => "macOS", _ => "Linux" };
        var arch = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "aarch64" : "amd64";
        var matching = launches.EnumerateArray()
            .Where(launch => launch.IsObject() && launch.Str("os") == osName && launch.Str("launcherPath") is not null)
            .ToList();
        var chosen = matching.Where(launch => launch.Str("arch") == arch).Concat(matching).FirstOrDefault();
        return chosen.ValueKind == JsonValueKind.Object ? chosen.Str("launcherPath") : null;
    }

    /// <summary>A build number as numbers, so <c>263.10</c> sorts after <c>263.9</c>.</summary>
    private static string BuildKey(string build)
    {
        return string.Join('.', build.Split('.').Select(part => int.TryParse(part, out var n) ? n.ToString("D8") : part));
    }

    /// <summary>Toolbox 1.x's layout: apps/&lt;product&gt;/ch-&lt;n&gt;/&lt;build&gt;.</summary>
    private static IEnumerable<string> ToolboxChannels(string apps)
    {
        return Children(apps).SelectMany(Children)
            .Where(channel => Path.GetFileName(channel).StartsWith("ch-", StringComparison.Ordinal))
            .SelectMany(Children);
    }

    private static IEnumerable<string> Children(string folder)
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
}
