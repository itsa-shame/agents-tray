using System.IO.Compression;
using System.Text.Json;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Domain.Launch.Methods;

namespace AgentsTray.Core.Tests.Services.Launch.Ide;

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
    public void A_jetbrains_ide_has_the_plugin_by_the_version_in_its_jar()
    {
        using var dir = new TempDir();
        var plugins = dir.Combine("plugins");

        Assert.Equal(LaunchHelperState.Missing, IdeHelpers.JetBrainsState(plugins));

        WriteJar(IdeHelpers.JetBrainsJar(plugins), "0.1.0");
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.JetBrainsState(plugins));

        WriteJar(IdeHelpers.JetBrainsJar(plugins), IdeHelpers.Version);
        Assert.Equal(LaunchHelperState.Installed, IdeHelpers.JetBrainsState(plugins));
    }

    [Fact]
    public void The_helpers_own_files_carry_the_version_and_ids_of_this_build()
    {
        using var package = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot, "helpers", "vscode", "package.json")));
        var root = package.RootElement;
        Assert.Equal(IdeHelpers.VsCodeExtensionId,
            root.GetProperty("publisher").GetString() + "." + root.GetProperty("name").GetString());
        Assert.Equal(IdeHelpers.Version, root.GetProperty("version").GetString());

        var plugin = File.ReadAllText(Path.Combine(RepoRoot, "helpers", "jetbrains", "src", "META-INF", "plugin.xml"));
        Assert.Contains($"<id>{IdeHelpers.JetBrainsPluginId}</id>", plugin);
        Assert.Contains($"<version>{IdeHelpers.Version}</version>", plugin);
    }

    [Fact]
    public void The_vsix_holds_the_manifest_and_the_extension_s_files()
    {
        using var dir = new TempDir();
        var vsix = dir.Combine("x.vsix");

        VsCodeExtensionPackage.Write(vsix);

        using var archive = ZipFile.OpenRead(vsix);
        var names = archive.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(["[Content_Types].xml", "extension.vsixmanifest", "extension/extension.js", "extension/package.json"],
            names);
        Assert.Contains($"Version=\"{IdeHelpers.Version}\" Publisher=\"agentstray\"", VsCodeExtensionPackage.Manifest());
    }

    private static void WriteJar(string path, string version)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.Delete(path);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using var writer = new StreamWriter(archive.CreateEntry("META-INF/plugin.xml").Open());
        writer.Write($"<idea-plugin><id>{IdeHelpers.JetBrainsPluginId}</id><version>{version}</version></idea-plugin>");
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "helpers", "vscode")))
                return dir.FullName;

        throw new DirectoryNotFoundException("helpers/vscode above the test's folder");
    }
}
