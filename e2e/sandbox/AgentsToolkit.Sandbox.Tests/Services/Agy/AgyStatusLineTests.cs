using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Agy;
using AgentsToolkit.Sandbox.Services.Agy.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Agy;

public class AgyStatusLineTests
{
    [Fact]
    public void The_input_carries_what_the_documented_status_line_json_has()
    {
        var quota = new JsonObject
            { ["gemini-3-pro"] = new JsonObject { ["remaining_fraction"] = 0.8, ["reset_time"] = "2026-12-05T00:00:00Z" } };
        var status = AgyStatus.Initial with
        {
            State = "working", Title = "Parser refactor", UsedTokens = 524_288, Quota = quota, PlanTier = "standard-tier"
        };

        var input = AgyStatusLine.Input("11111111-2222-4333-8444-555555555555", @"D:\Projects\site", status, "1.5.18");

        Assert.Equal("11111111-2222-4333-8444-555555555555", input["conversation_id"]!.GetValue<string>());
        Assert.Equal("Parser refactor", input["conversation_title"]!.GetValue<string>());
        Assert.Equal("working", input["agent_state"]!.GetValue<string>());
        Assert.Equal(@"D:\Projects\site", input["workspace"]!["project_dir"]!.GetValue<string>());
        Assert.Equal(50.0, input["context_window"]!["used_percentage"]!.GetValue<double>());
        Assert.Equal(0.8, input["quota"]!["gemini-3-pro"]!["remaining_fraction"]!.GetValue<double>());
        Assert.Equal("standard-tier", input["plan_tier"]!.GetValue<string>());
        Assert.False(input["tool_confirmation_pending"]!.GetValue<bool>());
    }
}
