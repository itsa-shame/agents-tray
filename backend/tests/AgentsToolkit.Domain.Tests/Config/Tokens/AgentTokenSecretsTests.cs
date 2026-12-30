using System.Text.RegularExpressions;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;

namespace AgentsToolkit.Domain.Tests.Config.Tokens;

public sealed partial class AgentTokenSecretsTests
{
    private static readonly AgentToken First = new("t1", "Work", new AgentSessions(true, false), []);
    private static readonly AgentToken Second = First with { Id = "t2" };

    [Fact]
    public void Every_token_gets_a_text_of_its_own_and_keeps_it()
    {
        var one = AgentTokenSecrets.None.For(new AgentTokens([First]));
        var two = one.For(new AgentTokens([First with { Name = "Renamed" }, Second]));

        Assert.Matches(Shape(), one.Of("t1")!);
        Assert.Equal(one.Of("t1"), two.Of("t1"));
        Assert.NotEqual(two.Of("t1"), two.Of("t2"));
        Assert.Same(two, two.For(new AgentTokens([First, Second])));
    }

    [Fact]
    public void Only_the_text_of_a_token_there_is_matches()
    {
        var both = AgentTokenSecrets.None.For(new AgentTokens([First, Second]));
        var deleted = both.Of("t1")!;
        var secrets = both.For(new AgentTokens([Second]));

        Assert.Equal("t1", both.Match(deleted));
        Assert.Null(secrets.Match(deleted));
        Assert.Equal("t2", secrets.Match(secrets.Of("t2")));
        Assert.Null(secrets.Match(secrets.Of("t2") + "x"));
        Assert.Null(secrets.Match(""));
        Assert.Null(secrets.Match(null));
    }

    [Fact]
    public void No_text_is_ever_printed()
    {
        var secrets = AgentTokenSecrets.None.For(new AgentTokens([First]));
        var stored = new StoredAgentToken(First, secrets.Of("t1")!);

        Assert.DoesNotContain(secrets.Of("t1")!, secrets.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(secrets.Of("t1")!, stored.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(secrets.Of("t1")!, (AppConfig.Defaults("/home/user") with { AgentTokenSecrets = secrets }).ToString(),
            StringComparison.Ordinal);
    }

    [GeneratedRegex(@"\Aatk_[A-Za-z0-9_-]{43}\z")]
    private static partial Regex Shape();
}
