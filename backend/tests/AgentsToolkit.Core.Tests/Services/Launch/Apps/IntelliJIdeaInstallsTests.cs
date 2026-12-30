using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;

namespace AgentsToolkit.Core.Tests.Services.Launch.Apps;

/// <summary>IntelliJ IDEA (Ultimate, the unified IDEA of 2025.3 on, Community) found where each system installs it.</summary>
public class IntelliJIdeaInstallsTests
{
    /// <summary>IDEA's product-info.json as its installs carry it (trimmed): one launcher per system.</summary>
    private static string ProductInfo(string code, string version, string build, string dataDirectory)
    {
        return $$"""
                 {
                   "name": "IntelliJ IDEA", "version": "{{version}}", "buildNumber": "{{build}}", "productCode": "{{code}}",
                   "dataDirectoryName": "{{dataDirectory}}", "svgIconPath": "bin/idea.svg", "productVendor": "JetBrains",
                   "launch": [
                     { "os": "Windows", "arch": "amd64", "launcherPath": "bin/idea64.exe" },
                     { "os": "Linux", "arch": "amd64", "launcherPath": "bin/idea" },
                     { "os": "macOS", "arch": "aarch64", "launcherPath": "../MacOS/idea" },
                     { "os": "macOS", "arch": "amd64", "launcherPath": "../MacOS/idea" }
                   ]
                 }
                 """;
    }

    private static string Ultimate => ProductInfo("IU", "2026.3.1", "263.8100.21", "IntelliJIdea2026.3");

    [Fact]
    public void Windows_finds_idea_in_program_files_and_in_toolbox_s_programs()
    {
        using var dir = new TempDir();
        var machine = new Machine(dir.Combine("home"), dir.Combine("local"), dir.Combine("roaming"), dir.Combine("pf"));
        dir.Write(Path.Combine("pf", "JetBrains", "IntelliJ IDEA 2026.3", "product-info.json"), Ultimate);
        dir.Write(Path.Combine("pf", "JetBrains", "IntelliJ IDEA 2026.3", "bin", "idea.svg"), "<svg/>");
        dir.Write(Path.Combine("local", "Programs", "IntelliJ IDEA Ultimate", "product-info.json"),
            ProductInfo("IU", "2026.2.4", "262.11000.5", "IntelliJIdea2026.2"));

        var idea = Assert.Single(JetBrainsInstalls.Find(HostOs.Windows,
            JetBrainsInstalls.CandidateHomes(HostOs.Windows, machine)));

        Assert.Equal("idea", idea.Id);
        Assert.Equal("IntelliJ IDEA 2026.3", idea.Name);
        Assert.Equal(dir.Combine("pf", "JetBrains", "IntelliJ IDEA 2026.3", "bin", "idea64.exe"), idea.Launcher);
        Assert.Equal(dir.Combine("pf", "JetBrains", "IntelliJ IDEA 2026.3", "bin", "idea.svg"), idea.Icon);
        Assert.Equal(Path.Combine(machine.AppData, "JetBrains", "IntelliJIdea2026.3", "plugins"),
            JetBrainsInstalls.PluginsFolder(HostOs.Windows, machine, idea.DataDirectoryName));
    }

    [Fact]
    public void MacOS_finds_the_idea_bundle_and_its_launcher_inside()
    {
        using var dir = new TempDir();
        var machine = new Machine(dir.Combine("home"), "", "", "") { SystemRoot = dir.Path };
        dir.Write(Path.Combine("Applications", "IntelliJ IDEA.app", "Contents", "Resources", "product-info.json"), Ultimate);

        var idea = Assert.Single(JetBrainsInstalls.Find(HostOs.MacOS,
            JetBrainsInstalls.CandidateHomes(HostOs.MacOS, machine)));

        Assert.Equal("idea", idea.Id);
        Assert.Equal(dir.Combine("Applications", "IntelliJ IDEA.app", "Contents", "MacOS", "idea"), idea.Launcher);
    }

    [Fact]
    public void Linux_finds_idea_from_toolbox_opt_and_snap()
    {
        foreach (var home in new[]
                 {
                     Path.Combine("home", ".local", "share", "JetBrains", "Toolbox", "apps", "intellij-idea-ultimate"),
                     Path.Combine("opt", "idea-IU-263.8100.21"),
                     Path.Combine("snap", "intellij-idea-ultimate", "current")
                 })
        {
            using var dir = new TempDir();
            var machine = new Machine(dir.Combine("home"), "", "", "") { SystemRoot = dir.Path };
            dir.Write(Path.Combine(home, "product-info.json"), Ultimate);

            var idea = Assert.Single(JetBrainsInstalls.Find(HostOs.Linux,
                JetBrainsInstalls.CandidateHomes(HostOs.Linux, machine)));

            Assert.Equal(dir.Combine(home, "bin", "idea"), idea.Launcher);
        }
    }

    [Fact]
    public void Ultimate_and_community_are_one_launch_method_the_newest_build()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("ce", "product-info.json"), ProductInfo("IC", "2024.3.7", "243.28141.18", "IdeaIC2024.3"));
        dir.Write(Path.Combine("iu", "product-info.json"), Ultimate);

        var idea = Assert.Single(JetBrainsInstalls.Find(HostOs.Windows, [dir.Combine("ce"), dir.Combine("iu")]));

        Assert.Equal(("idea", "263.8100.21", "IntelliJIdea2026.3"), (idea.Id, idea.Build, idea.DataDirectoryName));
    }
}
