using System.Globalization;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Design;

namespace AgentsTray.Core.Tests.Design;

public class AgentMarksTests
{
    [Fact]
    public void Every_agent_mark_is_absolute_lines_and_curves_with_finite_numbers()
    {
        foreach (var agent in AgentKinds.All)
        {
            var tokens = AgentMarks.For(agent).PathData.Split(' ');

            Assert.Equal("M", tokens[0]);
            Assert.All(tokens, token => Assert.True(
                token is "M" or "L" or "C" or "Z"
                || (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)),
                $"{agent}: unexpected token '{token}'"));
        }
    }

    [Fact]
    public void Only_claude_keeps_its_brand_colour_the_others_follow_the_text_colour()
    {
        Assert.Equal(new Rgba(0xD9, 0x77, 0x57), AgentMarks.For(AgentKind.Claude).Brand);
        Assert.Null(AgentMarks.For(AgentKind.Codex).Brand);
        Assert.Null(AgentMarks.For(AgentKind.Antigravity).Brand);
    }
}
