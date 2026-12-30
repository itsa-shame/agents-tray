using System.Globalization;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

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
                || (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                    double.IsFinite(value)),
                $"{agent}: unexpected token '{token}'"));
        }
    }

    /// <summary>
    ///     GTK fills every path non-zero, whatever its fill rule: the holes stay holes there only when they wind against
    ///     the shape around them.
    /// </summary>
    [Fact]
    public void Codex_holes_wind_against_its_square_so_any_fill_rule_leaves_them_open()
    {
        var areas = SubpathAreas(AgentMarks.For(AgentKind.Codex).PathData);

        Assert.Equal(3, areas.Count);
        Assert.All(areas.Skip(1),
            hole => Assert.True(Math.Sign(hole) == -Math.Sign(areas[0]), $"hole area {hole} vs square {areas[0]}"));
    }

    [Fact]
    public void Only_claude_keeps_its_brand_colour_the_others_follow_the_text_colour()
    {
        Assert.Equal(new Rgba(0xD9, 0x77, 0x57), AgentMarks.For(AgentKind.Claude).Brand);
        Assert.Null(AgentMarks.For(AgentKind.Codex).Brand);
        Assert.Null(AgentMarks.For(AgentKind.Antigravity).Brand);
    }

    /// <summary>The signed area of each subpath, from its points (a curve's end points are enough for its sign).</summary>
    private static List<double> SubpathAreas(string data)
    {
        var areas = new List<double>();
        var points = new List<(double X, double Y)>();
        var tokens = data.Split(' ');
        for (var i = 0; i < tokens.Length; i++)
            switch (tokens[i])
            {
                case "M" or "L":
                    points.Add((Number(tokens[i + 1]), Number(tokens[i + 2])));
                    i += 2;
                    break;
                case "C":
                    points.Add((Number(tokens[i + 5]), Number(tokens[i + 6])));
                    i += 6;
                    break;
                case "Z":
                    areas.Add(points.Select((p, k) =>
                        p.X * points[(k + 1) % points.Count].Y - points[(k + 1) % points.Count].X * p.Y).Sum() / 2);
                    points.Clear();
                    break;
            }

        return areas;
    }

    private static double Number(string token)
    {
        return double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}