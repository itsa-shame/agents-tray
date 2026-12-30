using System.Text.Json;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Tests.Services.Launch.Ide;

public class IdeHelpersTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    [Fact]
    public void A_vs_code_build_has_the_extension_by_its_newest_folder_not_marked_removed()
    {
        using var dir = new TempDir();
        var extensions = dir.Combine("extensions");

        Assert.Equal(LaunchHelperState.Missing, IdeHelpers.VsCodeState(extensions));

        Directory.CreateDirectory(Path.Combine(extensions, IdeHelpers.VsCodeExtensionId + "-0.9.0"));
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.VsCodeState(extensions));

        Directory.CreateDirectory(Path.Combine(extensions, IdeHelpers.VsCodeExtensionId + "-" + IdeHelpers.Version));
        Assert.Equal(LaunchHelperState.Installed, IdeHelpers.VsCodeState(extensions));

        File.WriteAllText(Path.Combine(extensions, ".obsolete"),
            $$"""{"{{IdeHelpers.VsCodeExtensionId}}-{{IdeHelpers.Version}}": true}""");
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.VsCodeState(extensions));
    }

    [Fact]
    public void A_jetbrains_ide_has_the_plugin_by_the_version_in_the_plugin_xml_of_a_jar_in_its_lib()
    {
        using var dir = new TempDir();
        var plugins = dir.Combine("plugins");
        var lib = Path.Combine(IdeHelpers.JetBrainsPluginFolder(plugins), "lib");

        Assert.Equal(LaunchHelperState.Missing, IdeHelpers.JetBrainsState(plugins));

        IdeHelperInstallerTests.WriteJar(Path.Combine(lib, "agents-toolkit-launcher-0.1.0.jar"), "0.1.0");
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.JetBrainsState(plugins));

        IdeHelperInstallerTests.WriteJar(Path.Combine(lib, $"agents-toolkit-launcher-{IdeHelpers.Version}.jar"),
            IdeHelpers.Version);
        Assert.Equal(LaunchHelperState.Installed, IdeHelpers.JetBrainsState(plugins));
    }

    [Fact]
    public void A_lib_without_the_plugin_s_plugin_xml_counts_as_an_outdated_plugin()
    {
        using var dir = new TempDir();
        var plugins = dir.Combine("plugins");
        dir.Write(Path.Combine("plugins", IdeHelpers.JetBrainsPluginName, "lib", "other.jar"), "not a zip");

        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.JetBrainsState(plugins));
    }

    [Fact]
    public void The_plugin_projects_carry_the_version_and_ids_of_this_build()
    {
        using var package = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot, "plugins", "vscode", "package.json")));
        var root = package.RootElement;
        Assert.Equal(IdeHelpers.VsCodeExtensionId,
            root.GetProperty("publisher").GetString() + "." + root.GetProperty("name").GetString());
        Assert.Equal(IdeHelpers.Version, root.GetProperty("version").GetString());

        // The build writes the jar's plugin.xml id and version from gradle.properties.
        var properties = File.ReadAllLines(Path.Combine(RepoRoot, "plugins", "jetbrains", "gradle.properties"))
            .Select(line => line.Replace(" ", ""))
            .ToList();
        Assert.Contains($"pluginId={IdeHelpers.JetBrainsPluginId}", properties);
        Assert.Contains($"pluginName={IdeHelpers.JetBrainsPluginName}", properties);
        Assert.Contains($"pluginVersion={IdeHelpers.Version}", properties);

        Assert.Equal(IdeHelpers.Version,
            File.ReadAllText(Path.Combine(RepoRoot, "plugins", "nvim", IdeHelpers.NeovimVersionFile)).Trim());
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "plugins", "vscode")))
                return dir.FullName;

        throw new DirectoryNotFoundException("plugins/vscode above the test's folder");
    }
}
