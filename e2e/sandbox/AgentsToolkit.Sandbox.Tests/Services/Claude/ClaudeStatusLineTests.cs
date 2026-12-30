using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Claude;
using AgentsToolkit.Sandbox.Services.Claude.Models;
using AgentsToolkit.Sandbox.Storage.Claude;

namespace AgentsToolkit.Sandbox.Tests.Services.Claude;

public class ClaudeStatusLineTests
{
    [Fact]
    public void A_settings_command_splits_into_program_and_words()
    {
        var (quotedProgram, quotedArguments) =
            ClaudeStatusLine.Split("\"C:/Program Files/Agents Toolkit/agents-toolkit-cli.exe\" statusline");
        var (plainProgram, plainArguments) = ClaudeStatusLine.Split("C:/tools/agents-toolkit-cli.exe statusline --agent claude");

        Assert.Equal("C:/Program Files/Agents Toolkit/agents-toolkit-cli.exe", quotedProgram);
        Assert.Equal(["statusline"], quotedArguments);
        Assert.Equal("C:/tools/agents-toolkit-cli.exe", plainProgram);
        Assert.Equal(["statusline", "--agent", "claude"], plainArguments);
    }

    [Fact]
    public void The_input_carries_the_session_context_and_limits_as_claude_code_sends_them()
    {
        var home = new ClaudeHome(Path.Combine(Path.GetTempPath(), "claude-home"));
        var session = new ClaudeSessionFiles(home, "11111111-2222-4333-8444-555555555555", Path.GetTempPath(), "2.1.0");
        var limits = new JsonObject
            { ["five_hour"] = new JsonObject { ["used_percentage"] = 30, ["resets_at"] = 1_800_000_000 } };
        var state = ClaudeState.Initial with { UsedTokens = 80_000, Limits = limits };

        var input = ClaudeStatusLine.Input(session, state);

        Assert.Equal("11111111-2222-4333-8444-555555555555", input["session_id"]!.GetValue<string>());
        Assert.Equal(ClaudeState.DefaultModel, input["model"]!["id"]!.GetValue<string>());
        Assert.Equal(40.0, input["context_window"]!["used_percentage"]!.GetValue<double>());
        Assert.Equal(200_000, input["context_window"]!["context_window_size"]!.GetValue<long>());
        Assert.Equal(80_000, Total(input["context_window"]!["current_usage"]!.AsObject()));
        Assert.Equal(30, input["rate_limits"]!["five_hour"]!["used_percentage"]!.GetValue<int>());
    }

    private static long Total(JsonObject usage)
    {
        return usage["input_tokens"]!.GetValue<long>() + usage["cache_creation_input_tokens"]!.GetValue<long>() +
               usage["cache_read_input_tokens"]!.GetValue<long>();
    }
}
