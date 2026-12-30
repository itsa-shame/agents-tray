using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Tests.Services.Launch.Apps;

public class VsCodeBuildsTests
{
    private static readonly string CodeCmd =
        "@echo off\r\nsetlocal\r\nset ELECTRON_RUN_AS_NODE=1\r\n\"%~dp0..\\Code.exe\" \"%~dp0..\\b26542a094\\resources\\app\\out\\cli.js\" %*\r\n";

    [Fact]
    public void A_windows_install_s_app_folder_is_the_one_its_code_cmd_names()
    {
        using var dir = new TempDir();
        dir.Write("Code/bin/code.cmd", CodeCmd);
        dir.Write("Code/b26542a094/resources/app/package.json", """{"version": "1.106.2"}""");
        dir.Write("Code/0ld0ld0ld/resources/app/package.json", """{"version": "1.105.0"}""");
        dir.Write("Code/Code.exe", "");
        var machine = new Machine(dir.Path, dir.Path, dir.Path, dir.Combine("none"));

        var found = VsCodeBuilds.Find(HostOs.Windows, machine,
                name => name == "code.cmd" ? dir.Combine("Code", "bin", "code.cmd") : null)
            .Single();

        Assert.Equal(LaunchAppIds.VsCode, found.App.Id);
        Assert.Equal("1.106.2", found.App.Version);
        Assert.Equal(dir.Combine("Code", "b26542a094", "resources", "app", "out", "cli.js"), found.Cli);
        Assert.Equal(Path.Combine(dir.Path, ".vscode", "extensions"), found.HelperFolder);
    }

    [Fact]
    public void An_older_install_keeps_its_app_folder_beside_the_executable()
    {
        using var dir = new TempDir();
        dir.Write("resources/app/package.json", "{}");

        Assert.Equal(dir.Combine("resources", "app"), VsCodeBuilds.WindowsAppFolder(dir.Path, VsCodeBuilds.All[0]));
    }
}
