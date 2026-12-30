using AgentsToolkit.Core.Services.Subscriptions.Helpers;

namespace AgentsToolkit.Core.Tests.Services.Subscriptions;

public class PlanLabelTests
{
    [Theory]
    [InlineData("max", "default_claude_max_5x", "Max 5x")]
    [InlineData("max", "default_claude_max_20x", "Max 20x")]
    [InlineData("pro", "default_claude_pro", "Pro")]
    [InlineData("team", null, "Team")]
    public void Names_the_plan(string subscription, string? tier, string expected)
    {
        var tierJson = tier is null ? "" : $",\"rateLimitTier\":\"{tier}\"";
        var json =
            $$$"""{"claudeAiOauth":{"accessToken":"secret","subscriptionType":"{{{subscription}}}"{{{tierJson}}}}}""";

        Assert.Equal(expected, PlanLabel.FromCredentials(json));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"claudeAiOauth":{}}""")]
    [InlineData("broken")]
    public void Unknown_plans_have_no_label(string json)
    {
        Assert.Null(PlanLabel.FromCredentials(json));
    }

    [Fact]
    public void Plan_label_reads_a_credentials_file()
    {
        using var dir = new TempDir();
        var path = dir.Write(".credentials.json",
            """{"claudeAiOauth":{"subscriptionType":"max","rateLimitTier":"default_claude_max_5x"}}""");

        Assert.Equal("Max 5x", PlanLabel.FromCredentialsFile(path));
        Assert.Null(PlanLabel.FromCredentialsFile(dir.Combine("missing.json")));
    }
}