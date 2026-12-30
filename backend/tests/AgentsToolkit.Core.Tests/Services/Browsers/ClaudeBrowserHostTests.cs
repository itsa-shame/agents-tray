using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Browsers;

namespace AgentsToolkit.Core.Tests.Services.Browsers;

public class ClaudeBrowserHostTests
{
    private static string Manifest(string program)
    {
        return new JsonObject
        {
            ["name"] = ClaudeBrowserHost.HostName,
            ["path"] = program,
            ["type"] = "stdio",
            ["allowed_origins"] = new JsonArray("chrome-extension://fcoeoabgfenejglbffodgkkbkcdhcgfn/")
        }.ToJsonString();
    }

    [Fact]
    public void A_manifest_pointing_into_a_deleted_folder_points_at_the_main_wrapper_and_keeps_the_rest()
    {
        using var dir = new TempDir();
        var removed = dir.Combine("data", "claude", "work");
        var main = dir.Write(Path.Combine(".claude", "chrome", "chrome-native-host.bat"), "@echo off");
        var into = dir.Write(Path.Combine("hosts", "a.json"),
            Manifest(Path.Combine(removed, "chrome", "chrome-native-host.bat")));
        var elsewhere = dir.Write(Path.Combine("hosts", "b.json"),
            Manifest(Path.Combine(dir.Path, "data", "claude", "work-2", "chrome", "chrome-native-host.bat")));
        var before = File.ReadAllText(elsewhere);

        var changed = ClaudeBrowserHost.RepointFrom([into, elsewhere, dir.Combine("hosts", "none.json")], removed, main);

        Assert.Equal([into], changed);
        var host = JsonNode.Parse(File.ReadAllText(into))!;
        Assert.Equal(main, (string?)host["path"]);
        Assert.Equal("stdio", (string?)host["type"]);
        Assert.Single(host["allowed_origins"]!.AsArray());
        Assert.Equal(before, File.ReadAllText(elsewhere));
    }

    [Fact]
    public void Without_the_main_wrapper_or_with_a_broken_manifest_nothing_changes()
    {
        using var dir = new TempDir();
        var removed = dir.Combine("work");
        var into = dir.Write("a.json", Manifest(Path.Combine(removed, "chrome", "chrome-native-host.bat")));
        var broken = dir.Write("b.json", "{not json");

        Assert.Empty(ClaudeBrowserHost.RepointFrom([into], removed, dir.Combine("missing.bat")));
        Assert.Empty(ClaudeBrowserHost.RepointFrom([broken], removed, dir.Write("main.bat", "")));
        Assert.Equal("{not json", File.ReadAllText(broken));
    }

    [Fact]
    public void Windows_keeps_one_manifest_and_the_others_one_per_browser()
    {
        var machine = new Machine("/home/user", "/local", "/roaming", "/programs");

        Assert.Equal([Path.Combine("/roaming", "Claude Code", "ChromeNativeHost", ClaudeBrowserHost.HostName + ".json")],
            ClaudeBrowserHost.Manifests(HostOs.Windows, machine, null));
        Assert.Equal(4, ClaudeBrowserHost.Manifests(HostOs.Linux, machine, null).Count);
        Assert.Contains(Path.Combine("/home/user", ".config", "google-chrome", "NativeMessagingHosts",
            ClaudeBrowserHost.HostName + ".json"), ClaudeBrowserHost.Manifests(HostOs.Linux, machine, null));
        Assert.EndsWith("chrome-native-host", ClaudeBrowserHost.Wrapper(HostOs.MacOS, "/home/user/.claude"));
    }
}
