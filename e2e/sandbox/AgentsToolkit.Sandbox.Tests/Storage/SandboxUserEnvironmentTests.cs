using System.Text.Json;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Sandbox.Storage;

namespace AgentsToolkit.Sandbox.Tests.Storage;

public sealed class SandboxUserEnvironmentTests : IDisposable
{
    private string File => Path.Combine(_folder.FullName, "user-environment.json");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-user-env-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void A_folder_joins_the_user_s_path_once_whatever_its_case()
    {
        System.IO.File.WriteAllText(File, """{"Path":"C:\\Tools","OTHER":"kept"}""");
        var environment = new SandboxUserEnvironment(new FileUserEnvironment(File));

        Assert.True(environment.AddToPath(@"C:\WinGet\Links"));
        Assert.False(environment.AddToPath(@"c:\winget\links"));

        var variables = JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(File))!;
        Assert.Equal(@"C:\Tools;C:\WinGet\Links", variables["Path"]);
        Assert.Equal("kept", variables["OTHER"]);
    }

    [Fact]
    public void Without_a_file_the_path_starts_with_the_folder()
    {
        var environment = new SandboxUserEnvironment(new FileUserEnvironment(File));

        Assert.True(environment.AddToPath(@"C:\WinGet\Links"));
        Assert.Contains(@"C:\\WinGet\\Links", System.IO.File.ReadAllText(File));
    }
}
