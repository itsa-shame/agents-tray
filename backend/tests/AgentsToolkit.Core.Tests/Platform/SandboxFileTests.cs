using System.Text.Json;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Platform;

public class SandboxFileTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "sbx-11111111");
    private static readonly string SandboxPath = Path.Combine(Root, "sandbox.json");

    [Fact]
    public void A_sandbox_file_gives_its_folders_urls_programs_and_the_process_scope()
    {
        var machine = SandboxFile.Parse(Json(new
        {
            home = Path.Combine(Root, "home"),
            localAppData = Path.Combine(Root, "home", "AppData", "Local"),
            appData = Path.Combine(Root, "home", "AppData", "Roaming"),
            programFiles = Path.Combine(Root, "programs"),
            userEnvironment = Path.Combine(Root, "user-environment.json"),
            systemRoot = Path.Combine(Root, "system"),
            urls = new Dictionary<string, string> { ["https://registry.npmjs.org/"] = "http://127.0.0.1:41234/npm/" },
            programs = new Dictionary<string, string> { ["/usr/bin/osascript"] = "/sbx/bin/osascript" }
        }), SandboxPath);

        Assert.Equal(Path.Combine(Root, "home"), machine.Home);
        Assert.Equal(Path.Combine(Root, "home", "AppData", "Local"), machine.LocalAppData);
        Assert.Equal(Path.Combine(Root, "programs"), machine.ProgramFiles);
        Assert.Equal(Path.Combine(Root, "user-environment.json"), machine.UserEnvironmentFile);
        Assert.Equal(Path.Combine(Root, "system"), machine.SystemRoot);
        Assert.False(machine.ReadsRegistry);
        Assert.Equal(new ProcessScope(Machine.SandboxVariable, SandboxPath), machine.Processes);
        Assert.Equal("http://127.0.0.1:41234/npm/@openai%2Fcodex",
            machine.Url(new Uri("https://registry.npmjs.org/@openai%2Fcodex")).OriginalString);
        Assert.Equal("/sbx/bin/osascript", machine.Program("/usr/bin/osascript"));
        Assert.Equal("wt.exe", machine.Program("wt.exe"));
    }

    [Fact]
    public void Without_a_system_root_the_machine_s_own_is_used()
    {
        Assert.Equal("/", SandboxFile.Parse(Json(Folders()), SandboxPath).SystemRoot);
    }

    [Fact]
    public void Other_urls_are_blocked_unless_the_file_says_otherwise()
    {
        var blocked = SandboxFile.Parse(Json(Folders()), SandboxPath);
        var open = SandboxFile.Parse(Json(Folders(blockOtherUrls: false)), SandboxPath);

        Assert.StartsWith(UrlRewrite.Blocked, blocked.Url(new Uri("https://api.github.com/repos/x")).OriginalString);
        Assert.Equal("https://api.github.com/repos/x", open.Url(new Uri("https://api.github.com/repos/x")).OriginalString);
    }

    [Theory]
    [InlineData("""{"localAppData": "x"}""")]
    [InlineData("""[]""")]
    [InlineData("""{"home": "relative/home", "localAppData": "a", "appData": "b", "programFiles": "c"}""")]
    public void A_file_without_full_folders_is_refused(string json)
    {
        Assert.Throws<InvalidDataException>(() => SandboxFile.Parse(json, SandboxPath));
    }

    [Fact]
    public void A_file_that_is_not_json_or_missing_is_refused()
    {
        Assert.Throws<InvalidDataException>(() => SandboxFile.Parse("{ home: ", SandboxPath));
        Assert.Throws<InvalidDataException>(() => SandboxFile.Load(Path.Combine(Root, "missing.json")));
    }

    [Fact]
    public void A_url_or_program_that_is_not_a_string_is_refused()
    {
        var json = Json(Folders()).Replace("\"urls\":{}", "\"urls\":{\"https://x/\":1}");

        Assert.Throws<InvalidDataException>(() => SandboxFile.Parse(json, SandboxPath));
    }

    private static object Folders(bool blockOtherUrls = true)
    {
        return new
        {
            home = Path.Combine(Root, "home"),
            localAppData = Path.Combine(Root, "local"),
            appData = Path.Combine(Root, "roaming"),
            programFiles = Path.Combine(Root, "programs"),
            urls = new Dictionary<string, string>(),
            blockOtherUrls
        };
    }

    private static string Json(object value)
    {
        return JsonSerializer.Serialize(value);
    }
}
