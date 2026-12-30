using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Installations;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Tests.Commands;

/// <summary>uninstall's removal of an own installer's files: only inside home, a link never followed.</summary>
public sealed class UninstallRemoveTests : IDisposable
{
    private string Home => _dir.Combine("home");

    private readonly TempDir _dir = new();
    private readonly InstallEnvironment _env;
    private readonly ListLogger _logger = new();

    public UninstallRemoveTests()
    {
        Directory.CreateDirectory(Home);
        _env = new InstallEnvironment(Host.Current, Home, null, null, null, []);
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void Removes_a_file_and_a_folder_with_its_content()
    {
        var file = Write(Path.Combine(Home, "claude.exe"));
        var folder = Path.Combine(Home, ".local", "share", "claude");
        Write(Path.Combine(folder, "versions", "2.1.3"));

        var code = Remove(file, folder);

        Assert.Equal(ExitCodes.Ok, code);
        Assert.False(File.Exists(file));
        Assert.False(Directory.Exists(folder));
        Assert.Equal(new[] { $"Removed {file}", $"Removed {folder}" }, _logger.At(LogLevel.Information));
    }

    [Fact]
    public void A_link_goes_and_its_target_stays()
    {
        var target = Path.Combine(Home, "packages", "standalone");
        var inside = Write(Path.Combine(target, "codex.exe"));
        var link = Path.Combine(Home, "Programs", "Codex");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        Links.ToFolder(link, target);

        var code = Remove(link);

        Assert.Equal(ExitCodes.Ok, code);
        Assert.False(Directory.Exists(link));
        Assert.True(File.Exists(inside));
    }

    [Fact]
    public void A_dangling_link_goes()
    {
        var target = Path.Combine(Home, "gone");
        Directory.CreateDirectory(target);
        var link = Path.Combine(Home, "link");
        Links.ToFolder(link, target);
        Directory.Delete(target);

        var code = Remove(link);

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Null(new FileInfo(link).LinkTarget);
        Assert.False(Directory.Exists(link) || File.Exists(link));
    }

    [Fact]
    public void A_path_already_gone_is_reported()
    {
        var path = Path.Combine(Home, "nothing");

        Assert.Equal(ExitCodes.Ok, Remove(path));
        Assert.Equal(new[] { $"Already gone: {path}" }, _logger.At(LogLevel.Information));
    }

    [Fact]
    public void A_path_outside_home_is_left_alone_and_the_others_still_go()
    {
        var outside = Write(_dir.Combine("outside", "agy.exe"));
        var inside = Write(Path.Combine(Home, "agy.exe"));

        var code = Remove(outside, inside);

        Assert.Equal(ExitCodes.Failed, code);
        Assert.True(File.Exists(outside));
        Assert.False(File.Exists(inside));
        Assert.Equal(new[] { $"Left alone (outside your home folder): {outside}" }, _logger.At(LogLevel.Warning));
    }

    [Fact]
    public void The_home_folder_itself_is_left_alone()
    {
        Assert.Equal(ExitCodes.Failed, Remove(Home));
        Assert.True(Directory.Exists(Home));
    }

    private int Remove(params string[] paths)
    {
        return UninstallCommand.Remove(new SwitchPlan.RemoveFiles(paths), _env, _logger);
    }

    private static string Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }
}
