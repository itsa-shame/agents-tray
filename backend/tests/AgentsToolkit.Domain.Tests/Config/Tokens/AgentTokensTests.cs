using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;

namespace AgentsToolkit.Domain.Tests.Config.Tokens;

public sealed class AgentTokensTests
{
    private static readonly AgentSessions Open = new(true, false);
    private static readonly AgentSessions Headless = new(false, true);

    private static readonly AgentToken Work = new("t1", "Work", Open, ["main", "work"], true);
    private static readonly AgentToken Review = new("t2", "Review", Headless, ["codex"]);

    [Fact]
    public void A_subscription_has_the_token_that_names_it_and_nobody_else_s()
    {
        var tokens = new AgentTokens([Work, Review]);

        Assert.Equal(Work, tokens.For("work"));
        Assert.Equal(Review, tokens.For("codex"));
        Assert.Null(tokens.For("antigravity"));
        Assert.Equal(new AgentSessions(true, true), tokens.Allowed);
    }

    [Fact]
    public void A_token_takes_its_subscriptions_from_the_others()
    {
        var tokens = new AgentTokens([Work, Review]).With(Review with { Subscriptions = ["codex", "work"] });

        Assert.Equal(["main"], tokens.Find("t1")!.Subscriptions);
        Assert.True(tokens.Find("t1")!.Skill);
        Assert.Equal(["codex", "work"], tokens.Find("t2")!.Subscriptions);
        Assert.Equal(["t1", "t2"], tokens.Items.Select(token => token.Id));
    }

    [Fact]
    public void What_is_not_a_token_is_dropped_and_a_subscription_stays_with_the_first()
    {
        var tokens = new AgentTokens([
            Work, Work with { Name = "Twice" }, new AgentToken("Bad id", "x", Open, []), new AgentToken("t3", "  ", Open, []),
            new AgentToken("t4", " " + new string('n', 40), Open, ["work", "../x", "codex"])
        ]);

        Assert.Equal(["t1", "t4"], tokens.Items.Select(token => token.Id));
        Assert.Equal(new string('n', AgentToken.MaxNameLength), tokens.Items[1].Name);
        Assert.Equal(["codex"], tokens.Items[1].Subscriptions);
    }

    [Fact]
    public void Sending_means_nothing_without_opening()
    {
        var token = new AgentTokens([Work with { Allowed = new AgentSessions(false, true, true) }]).Items[0];

        Assert.Equal(Headless, token.Allowed);
        Assert.Equal(new AgentSessions(true, false, true), new AgentSessions(true, false, true).Normalized());
    }

    [Fact]
    public void A_removed_subscription_leaves_its_token()
    {
        var tokens = new AgentTokens([Work, Review]).KeepingTo(["main", "codex"]);

        Assert.Equal(["main"], tokens.Find("t1")!.Subscriptions);
        Assert.Equal(["codex"], tokens.Find("t2")!.Subscriptions);
    }

    [Fact]
    public void Tokens_compare_by_value_the_subscriptions_order_aside()
    {
        Assert.Equal(new AgentTokens([Work]), new AgentTokens([Work with { Subscriptions = ["work", "main"] }]));
        Assert.True(new AgentTokens([Work]) != new AgentTokens([Work with { Subscriptions = ["work"] }]));
        Assert.True(new AgentTokens([Work]) != new AgentTokens([Work with { Skill = false }]));
        Assert.True(new AgentTokens([]) == AgentTokens.None);
    }
}
