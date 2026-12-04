using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Tests.Instance;

public class LaunchWireTests
{
    private static readonly LaunchQuery ClaudeQuery = new(AgentKind.Claude, "team", null);

    [Fact]
    public void A_query_reads_back_as_written()
    {
        Assert.Equal(SampleLaunch.CodexQuery, LaunchWire.DecodeQuery(LaunchWire.Encode(SampleLaunch.CodexQuery)));
        Assert.Equal(ClaudeQuery, LaunchWire.DecodeQuery(LaunchWire.Encode(ClaudeQuery)));
    }

    [Theory]
    [InlineData("{\"agent\": \"cursor\", \"account\": \"main\", \"config\": null}")]
    [InlineData("{\"agent\": \"claude\", \"account\": \"../main\", \"config\": null}")]
    [InlineData("{\"agent\": \"claude\", \"account\": \"main\", \"config\": \"No Spaces\"}")]
    [InlineData("{\"agent\": \"claude\", \"account\": \"main\", \"config\": 7}")]
    [InlineData("{\"agent\": \"claude\", \"account\": \"main\"}")]
    [InlineData("[\"claude\"]")]
    [InlineData("not json")]
    public void A_query_that_is_not_valid_is_no_query(string json)
    {
        Assert.Null(LaunchWire.DecodeQuery(json));
    }

    [Fact]
    public void An_answer_reads_back_as_written()
    {
        var withoutAccount = new LaunchSettings(AgentVersionPref.None, null, null);

        Assert.Equal(new LaunchAnswer(SampleLaunch.CodexSettings, null),
            LaunchWire.DecodeAnswer(LaunchWire.Encode(SampleLaunch.CodexSettings), SampleLaunch.CodexQuery));
        Assert.Equal(new LaunchAnswer(withoutAccount, null),
            LaunchWire.DecodeAnswer(LaunchWire.Encode(withoutAccount), ClaudeQuery));
    }

    [Fact]
    public void A_protected_token_and_any_text_travel_on_one_line()
    {
        var team = new Account("team", "Команда\n\"A\"", false, "AQAAANCMnd8BFdER/+token==",
            SampleLaunch.Created);
        var settings = new LaunchSettings(AgentVersionPref.None, team, null);

        var json = LaunchWire.Encode(settings);

        Assert.DoesNotContain('\n', json);
        Assert.Equal(team, LaunchWire.DecodeAnswer(json, ClaudeQuery).Settings?.Account);
    }

    [Fact]
    public void An_app_that_cannot_answer_yet_or_does_not_answer_sends_the_client_on_quietly()
    {
        Assert.Equal(LaunchAnswer.None, LaunchWire.DecodeAnswer(LaunchWire.Encode((LaunchSettings?)null), ClaudeQuery));
        Assert.Equal(LaunchAnswer.None, LaunchWire.DecodeAnswer("", ClaudeQuery));
    }

    [Theory]
    [InlineData("not json", "not a JSON object")]
    [InlineData("{\"status\": \"maybe\"}", "no status")]
    [InlineData("{\"status\": \"ok\", \"account\": null, \"configs\": null}", "the install")]
    [InlineData("{\"status\": \"ok\", \"pref\": {\"install\": 1, \"pinned\": null}, \"account\": null, \"configs\": null}",
        "the install")]
    [InlineData("{\"status\": \"ok\", \"pref\": {\"install\": null, \"pinned\": null}, \"configs\": null}",
        "the subscription")]
    [InlineData("{\"status\": \"ok\", \"pref\": {\"install\": null, \"pinned\": null}, \"account\": [], \"configs\": null}",
        "the subscription")]
    [InlineData("{\"status\": \"ok\", \"pref\": {\"install\": null, \"pinned\": null}, \"account\": null}",
        "the configurations")]
    [InlineData("{\"status\": \"ok\", \"pref\": {\"install\": null, \"pinned\": null}, \"account\": null, \"configs\": []}",
        "the configurations")]
    public void An_answer_of_another_shape_is_not_used(string json, string problem)
    {
        Assert.Equal(LaunchAnswer.Bad(problem), LaunchWire.DecodeAnswer(json, ClaudeQuery));
    }

    [Fact]
    public void An_answer_about_another_subscription_is_not_used()
    {
        var json = LaunchWire.Encode(SampleLaunch.CodexSettings);

        Assert.Equal(LaunchAnswer.Bad("the subscription"),
            LaunchWire.DecodeAnswer(json, SampleLaunch.CodexQuery with { AccountId = "home" }));
    }

    [Fact]
    public void Values_are_read_the_way_the_database_rows_are()
    {
        var json = """
                   {"status": "ok", "pref": {"install": "codex", "pinned": "latest"},
                    "account": {"id": "work", "agent": "cursor", "name": "Work", "main": false, "token": null,
                                "created": "2026-11-20T09:30:00.0000000+03:00"},
                    "configs": [{"id": "Bad Id", "name": "Bad", "args": [], "env": []},
                                {"id": "plan", "name": "  Plan  ", "args": [{"flag": "", "value": "x"},
                                 {"flag": "--model", "value": "gpt-5"}], "env": [{"name": "", "value": "1"}]},
                                {"id": "plan", "name": "Again", "args": [], "env": []}]}
                   """.ReplaceLineEndings(" ");

        var settings = LaunchWire.DecodeAnswer(json, SampleLaunch.CodexQuery).Settings;

        Assert.NotNull(settings);
        Assert.Equal(AgentVersionPref.None, settings.Pref);
        Assert.Null(settings.Account);
        var plan = Assert.Single(settings.Configs!);
        Assert.Equal(new LaunchConfig("plan", "Plan", [new LaunchArgument("--model", "gpt-5")], []), plan);
    }
}
