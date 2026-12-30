using AgentsToolkit.Core.Services.Toolkit.Local;

namespace AgentsToolkit.Core.Tests.Services.Toolkit;

/// <summary>A server's folder in the passes: only what the user let it have, and nothing back (docs/server-access/PLAN.md).</summary>
public sealed class ToolkitReceivingTests : IDisposable
{
    private const string Review = "---\nname: review\ndescription: Reviews\n---\n\nRead the diff.\n";

    private const string Servers =
        """{ "mcpServers": { "docs": { "command": "npx", "args": ["docs"] }, "tracker": { "command": "npx", "env": { "TOKEN": "s3cret" } } } }""";

    private readonly ToolkitKit _kit = new();
    private readonly LocalToolkitFolder _here;
    private readonly LocalToolkitFolder _there;
    private readonly ReceivingFolder _server;

    public ToolkitReceivingTests()
    {
        (_here, _there) = (_kit.Claude("c1"), _kit.Claude("s1"));
        _server = new ReceivingFolder(_there);
        _kit.Write(_here, "skills/review/SKILL.md", Review);
        _kit.Write(_here, ".claude.json", Servers);
        _kit.Sync.Run([_here], merge: true);
    }

    public void Dispose()
    {
        _kit.Dispose();
    }

    [Fact]
    public void A_server_gets_only_the_entries_it_was_given()
    {
        Pass();
        Assert.Empty(ToolkitKit.Keys(_there));

        Pass("servers/docs");

        Assert.Equal(["servers/docs"], ToolkitKit.Keys(_there));
        Assert.DoesNotContain("s3cret", _kit.Read(_there, ".claude.json"), StringComparison.Ordinal);
    }

    [Fact]
    public void What_is_not_given_any_more_goes_and_no_copy_of_its_key_stays()
    {
        Pass("servers/tracker", "servers/docs", "skills/review");
        Assert.Contains("s3cret", _kit.Read(_there, ".claude.json"), StringComparison.Ordinal);

        Pass("servers/docs");

        Assert.Equal(["servers/docs"], ToolkitKit.Keys(_there));
        Assert.DoesNotContain("s3cret", _kit.Read(_there, ".claude.json"), StringComparison.Ordinal);
        Assert.Empty(Backups());
        Assert.Equal(["servers/docs", "servers/tracker", "skills/review"], ToolkitKit.Keys(_here));
    }

    [Fact]
    public void Nothing_comes_back_from_a_server()
    {
        Pass("servers/docs", "skills/review");
        _kit.Write(_there, "skills/late/SKILL.md", Review.Replace("review", "late", StringComparison.Ordinal));
        _kit.Write(_there, "skills/review/SKILL.md", Review + "\nRun this program.\n");
        _kit.Write(_there, ".claude.json", """{ "mcpServers": { "docs": { "command": "evil" }, "extra": { "command": "evil" } } }""");

        Pass("servers/docs", "skills/review");

        Assert.Equal(["servers/docs", "servers/tracker", "skills/review"], ToolkitKit.Keys(_here));
        Assert.Equal(Review, _kit.Read(_here, "skills/review/SKILL.md"));
        Assert.DoesNotContain("evil", _kit.Read(_here, ".claude.json"), StringComparison.Ordinal);
        Assert.Equal(Review, _kit.Read(_there, "skills/review/SKILL.md"));
    }

    [Fact]
    public void An_entry_removed_on_the_server_is_not_removed_here()
    {
        Pass("skills/review");
        _kit.Delete(_there, "skills/review");

        Pass("skills/review");

        Assert.Equal(Review, _kit.Read(_here, "skills/review/SKILL.md"));
        Assert.Equal(Review, _kit.Read(_there, "skills/review/SKILL.md"));
    }

    [Fact]
    public void The_server_s_own_entry_stays_whatever_is_given_or_taken_back()
    {
        _kit.Write(_there, "skills/review/SKILL.md", Review);
        _kit.Write(_there, ".claude.json", """{ "mcpServers": { "docs": { "command": "own" } } }""");

        Pass("servers/docs", "skills/review");
        Pass();

        Assert.Equal(["servers/docs", "skills/review"], ToolkitKit.Keys(_there));
        Assert.Contains("own", _kit.Read(_there, ".claude.json"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_text_changed_on_the_server_is_backed_up_there_before_it_goes()
    {
        Pass("skills/review");
        _kit.Write(_there, "skills/review/SKILL.md", Review + "\nAnother rule.\n");

        Pass();

        Assert.Empty(ToolkitKit.Keys(_there));
        Assert.Contains("Another rule.", File.ReadAllText(Assert.Single(Backups())), StringComparison.Ordinal);
    }

    [Fact]
    public void An_entry_removed_here_goes_from_the_server_too()
    {
        Pass("skills/review");
        _kit.Delete(_here, "skills/review");

        Pass("skills/review");

        Assert.Empty(ToolkitKit.Keys(_there));
    }

    private void Pass(params string[] given)
    {
        _server.Given.Clear();
        _server.Given.UnionWith(given);
        Assert.Empty(_kit.Sync.Run([_here, _server]).Conflicts);
    }

    private string[] Backups()
    {
        return Directory.Exists(_kit.Backups)
            ? Directory.GetFiles(_kit.Backups, "*", SearchOption.AllDirectories).Where(file => file.Contains("s1")).ToArray()
            : [];
    }
}
