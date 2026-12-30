using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Platform;

public class MachineTests
{
    private static readonly Machine Plain = new("/home/user", "/home/user/.local", "/home/user/.config", "/opt");

    [Fact]
    public void The_real_machine_is_read_once_and_redirects_nothing()
    {
        // A test run never sets AGENTS_TOOLKIT_SANDBOX and is no test build: Current is this machine.
        Assert.Same(Machine.Current, Machine.Current);
        Assert.True(Machine.Current.ReadsRegistry);
        Assert.Null(Machine.Current.Processes);
        Assert.Equal(Host.HomeDirectory(), Machine.Current.Home);
        Assert.Equal(new Uri("https://registry.npmjs.org/x"), Machine.Current.Url(new Uri("https://registry.npmjs.org/x")));
        Assert.Equal("https://claude.ai/install.ps1", Machine.Current.Url("https://claude.ai/install.ps1"));
        Assert.Equal("/usr/bin/osascript", Machine.Current.Program("/usr/bin/osascript"));
    }

    [Fact]
    public void Urls_written_into_commands_follow_the_rewrite()
    {
        var machine = Plain with
        {
            Urls = new UrlRewrite([new UrlPrefix("https://claude.ai/", "http://127.0.0.1:5000/claude/")], true)
        };

        Assert.Equal("http://127.0.0.1:5000/claude/install.ps1", machine.Url("https://claude.ai/install.ps1"));
    }

    [Fact]
    public void Programs_are_mapped_by_their_exact_path()
    {
        var machine = Plain with
        {
            Programs = new Dictionary<string, string> { ["/usr/bin/osascript"] = "/sbx/bin/osascript" }
        };

        Assert.Equal("/sbx/bin/osascript", machine.Program("/usr/bin/osascript"));
        Assert.Equal("osascript", machine.Program("osascript"));
    }
}
