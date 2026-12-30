using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;

namespace AgentsToolkit.Core.Tests.Services.Launch.Apps;

public class JetBrainsInstallsTests
{
    private static string ProductInfo(string name, string code, string version, string build, string vendor = "JetBrains")
    {
        return $$"""
                 {
                   "name": "{{name}}", "version": "{{version}}", "buildNumber": "{{build}}", "productCode": "{{code}}",
                   "dataDirectoryName": "{{name}}{{version[..6]}}", "svgIconPath": "bin/icon.svg", "productVendor": "{{vendor}}",
                   "launch": [
                     { "os": "Windows", "arch": "aarch64", "launcherPath": "bin/arm64.exe" },
                     { "os": "Windows", "arch": "amd64", "launcherPath": "bin/{{name.ToLowerInvariant()}}64.exe" },
                     { "os": "Linux", "arch": "amd64", "launcherPath": "bin/{{name.ToLowerInvariant()}}" }
                   ]
                 }
                 """;
    }

    [Fact]
    public void An_install_is_read_from_its_product_info()
    {
        using var dir = new TempDir();
        dir.Write("WebStorm/product-info.json", ProductInfo("WebStorm", "WS", "2026.3.0.1", "263.7307.348"));
        dir.Write("WebStorm/bin/icon.svg", "<svg/>");

        var install = JetBrainsInstalls.Read(HostOs.Linux, dir.Combine("WebStorm"));

        Assert.NotNull(install);
        Assert.Equal("webstorm", install.Id);
        Assert.Equal("WebStorm 2026.3", install.Name);
        Assert.Equal("WebStorm2026.3", install.DataDirectoryName);
        Assert.Equal(dir.Combine("WebStorm", "bin", "webstorm"), install.Launcher);
        Assert.Equal(dir.Combine("WebStorm", "bin", "icon.svg"), install.Icon);
    }

    [Fact]
    public void One_install_per_product_the_newest_build_and_only_jetbrains_ones()
    {
        using var dir = new TempDir();
        dir.Write("a/product-info.json", ProductInfo("Rider", "RD", "2026.2.1", "262.9.100"));
        dir.Write("b/product-info.json", ProductInfo("Rider", "RD", "2026.3.0", "263.10.1"));
        dir.Write("c/product-info.json", ProductInfo("Rider", "RD", "2026.3.0", "263.9.900"));
        dir.Write("d/product-info.json", ProductInfo("Studio", "AI", "2026.1.1", "261.1.1", "Google"));
        dir.Write("e/product-info.json", "not json");

        var installs = JetBrainsInstalls.Find(HostOs.Windows,
            new[] { "a", "b", "c", "d", "e", "missing" }.Select(name => dir.Combine(name)));

        var rider = Assert.Single(installs);
        Assert.Equal("263.10.1", rider.Build);
        // The launcher of this machine's architecture: arm64.exe on an Arm machine (a macOS runner), else rider64.exe.
        var launcher = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64.exe" : "rider64.exe";
        Assert.Equal(dir.Combine("b", "bin", launcher), rider.Launcher);
        Assert.Null(rider.Icon);
    }

    [Fact]
    public void Plugins_go_into_the_ide_s_folder_of_each_os()
    {
        var machine = new Machine("/home/user", "/home/user/.local/share", "/home/user/.config", "/opt");

        Assert.Equal(Path.Combine("/home/user/.config", "JetBrains", "Rider2026.3", "plugins"),
            JetBrainsInstalls.PluginsFolder(HostOs.Windows, machine, "Rider2026.3"));
        Assert.Equal(Path.Combine("/home/user", "Library", "Application Support", "JetBrains", "Rider2026.3", "plugins"),
            JetBrainsInstalls.PluginsFolder(HostOs.MacOS, machine, "Rider2026.3"));
    }
}
