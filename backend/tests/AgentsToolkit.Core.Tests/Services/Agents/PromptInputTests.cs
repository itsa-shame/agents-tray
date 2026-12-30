using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Tests.Services.Agents;

public sealed class PromptInputTests
{
    [Fact]
    public void A_prompt_within_both_limits_is_shown()
    {
        var input = new PromptInput(false, 10, 2);

        Assert.True(input.Shows("12345\n7890"));
        Assert.False(input.Shows("12345\n78901"));
        Assert.False(input.Shows("1\n2\n3"));
    }

    [Fact]
    public void An_input_that_unfolds_shows_any_prompt()
    {
        Assert.True(new PromptInput(true).Shows(new string('x', 50_000)));
    }
}
