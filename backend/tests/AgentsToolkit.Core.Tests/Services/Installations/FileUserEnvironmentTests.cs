using AgentsToolkit.Core.Services.Installations.Freeze;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public sealed class FileUserEnvironmentTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-userenv-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void Variables_are_set_read_and_removed_in_the_file()
    {
        var path = Path.Combine(_folder.FullName, "user-environment.json");
        var environment = new FileUserEnvironment(path);

        environment.Set("AGY_CLI_DISABLE_AUTO_UPDATE", "1");
        environment.Set("OTHER", "x");
        environment.Set("OTHER", null);

        Assert.Equal(path, environment.Where);
        Assert.Equal("1", new FileUserEnvironment(path).Get("AGY_CLI_DISABLE_AUTO_UPDATE"));
        Assert.Null(environment.Get("OTHER"));
        Assert.Equal("""{"AGY_CLI_DISABLE_AUTO_UPDATE":"1"}""", File.ReadAllText(path));
    }

    [Fact]
    public void A_missing_or_broken_file_holds_no_variables()
    {
        var missing = new FileUserEnvironment(Path.Combine(_folder.FullName, "missing.json"));
        var brokenPath = Path.Combine(_folder.FullName, "broken.json");
        File.WriteAllText(brokenPath, "{ not json");

        Assert.Null(missing.Get("ANY"));
        Assert.Null(new FileUserEnvironment(brokenPath).Get("ANY"));
    }
}
