using AgentsToolkit.Core.Services.ServerSessions;

namespace AgentsToolkit.Core.Tests.Services.ServerSessions;

public sealed class ServerProjectsTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "at-projects-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_home)) Directory.Delete(_home, true);
    }

    [Fact]
    public void A_copy_s_folder_is_made_once_under_projects_and_kept()
    {
        var projects = new ServerProjects(_home);

        var folder = projects.Prepare("site-0a1b2c3d");
        File.WriteAllText(Path.Combine(folder, "kept.txt"), "x");
        var again = projects.Prepare("site-0a1b2c3d");

        Assert.Equal(Path.Combine(_home, "projects", "site-0a1b2c3d"), folder);
        Assert.Equal(folder, again);
        Assert.True(File.Exists(Path.Combine(folder, "kept.txt")));
        if (OperatingSystem.IsWindows()) return;

        var ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        Assert.Equal(ownerOnly, File.GetUnixFileMode(projects.Root));
        Assert.Equal(ownerOnly, File.GetUnixFileMode(folder));
    }

    [Theory]
    [InlineData("../etc")]
    [InlineData("site")]
    [InlineData("Site-0a1b2c3d")]
    [InlineData("")]
    public void A_name_that_is_not_a_copy_s_is_refused_and_nothing_is_made(string name)
    {
        Assert.Throws<ArgumentException>(() => new ServerProjects(_home).Prepare(name));
        Assert.False(Directory.Exists(_home));
    }
}
