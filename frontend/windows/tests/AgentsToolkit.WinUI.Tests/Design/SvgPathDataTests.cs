using System.Globalization;
using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

public class SvgPathDataTests
{
    private static string Describe(IEnumerable<PathSegment> segments)
    {
        return string.Join(" | ",
            segments.Select(s =>
                s.Command + (s.Args.Count == 0
                    ? ""
                    : " " + string.Join(" ", s.Args.Select(a => a.ToString(CultureInfo.InvariantCulture))))));
    }

    [Theory]
    [InlineData("M0 0a6.105 6.105 0 013.046-.415", "M 0 0 | a 6.105 6.105 0 0 1 3.046 -0.415")]
    [InlineData("m50.228 170.321 50.357-28.257.843-2.463", "m 50.228 170.321 | l 50.357 -28.257 | l 0.843 -2.463")]
    [InlineData("M79.917,75.250 C84.583,78.750 91.583,76.417 85.167,70.000 Z",
        "M 79.917 75.25 | C 84.583 78.75 91.583 76.417 85.167 70 | Z")]
    [InlineData("M1e2-1E-1h.5v-.25", "M 100 -0.1 | h 0.5 | v -0.25")]
    [InlineData("M0 0a.5.5 0 1 0 1 1 .5.5 0 0 11 1z", "M 0 0 | a 0.5 0.5 0 1 0 1 1 | a 0.5 0.5 0 0 1 1 1 | z")]
    public void Parses_the_compact_svg_grammar(string data, string expected)
    {
        Assert.Equal(expected, Describe(SvgPathData.Parse(data)));
    }

    [Theory]
    [InlineData("M0 0 X1 1")]
    [InlineData("M0 0 a1 1 0 2 1 1 1")]
    [InlineData("1 2")]
    [InlineData("M0")]
    [InlineData("M0 0 C1 1 2 2")]
    [InlineData("M0 0 Z 1")]
    [InlineData("")]
    public void Rejects_malformed_path_data(string data)
    {
        Assert.Throws<FormatException>(() => SvgPathData.Parse(data));
    }

    [Theory]
    [InlineData("m1 1 h2 v2 l-1 1 z m1 0 l1 1", "M 1 1 L 3 1 L 3 3 L 2 4 Z M 2 1 L 3 2")]
    [InlineData("M0 0 1 1 2 2", "M 0 0 L 1 1 L 2 2")]
    [InlineData("M0 0 H5 V5 h-1 v-1", "M 0 0 L 5 0 L 5 5 L 4 5 L 4 4")]
    [InlineData("M0 0 C1 0 2 1 2 2 S3 4 4 4", "M 0 0 C 1 0 2 1 2 2 C 2 3 3 4 4 4")]
    [InlineData("M0 0 L2 2 S3 4 4 4", "M 0 0 L 2 2 C 2 2 3 4 4 4")]
    [InlineData("M0 0 Q3 0 3 3", "M 0 0 C 2 0 3 1 3 3")]
    [InlineData("M0 0 Q3 0 3 3 T6 6", "M 0 0 C 2 0 3 1 3 3 C 3 5 4 6 6 6")]
    [InlineData("M0 0 c1 0 2 1 2 2 s1 2 2 2", "M 0 0 C 1 0 2 1 2 2 C 2 3 3 4 4 4")]
    public void Simplifies_to_absolute_lines_and_cubic_curves(string data, string expected)
    {
        Assert.Equal(expected, SvgPathData.Simplify(data));
    }

    [Fact]
    public void A_half_circle_becomes_two_quarter_curves_ending_exactly_at_the_arc_end()
    {
        Assert.Equal("M 0 0 C 0 -0.5523 0.4477 -1 1 -1 C 1.5523 -1 2 -0.5523 2 0",
            SvgPathData.Simplify("M0 0 A1 1 0 0 1 2 0"));
    }

    /// <summary>XAML path data may start with its fill rule (the robot mark's F1); it stays in front of the simplified path.</summary>
    [Theory]
    [InlineData("F1 M0 0 A1 1 0 0 1 2 0", "F1 M 0 0 C 0 -0.5523 0.4477 -1 1 -1 C 1.5523 -1 2 -0.5523 2 0")]
    [InlineData(" F0M0 0 L1 1", "F0 M 0 0 L 1 1")]
    [InlineData("M0 0 A1 1 0 0 1 2 0", "M 0 0 C 0 -0.5523 0.4477 -1 1 -1 C 1.5523 -1 2 -0.5523 2 0")]
    public void Xaml_data_keeps_its_fill_rule_and_loses_its_arcs(string data, string expected)
    {
        Assert.Equal(expected, SvgPathData.SimplifyXaml(data));
    }

    /// <summary>What Stretch.Uniform does, for a backend that ignores it (GTK): the outline scaled to the box and centred.</summary>
    [Theory]
    [InlineData("M0 0 L10 0 L10 20 Z", 10, "M 2.5 0 L 7.5 0 L 7.5 10 Z")]
    [InlineData("M2 2 L6 2 L6 4 Z", 8, "M 0 2 L 8 2 L 8 6 Z")]
    [InlineData("F1 M0 0 L2 2", 4, "F1 M 0 0 L 4 4")]
    [InlineData("M0 0 C 0 4 4 4 4 0", 8, "M 0 0 C 0 8 8 8 8 0")]
    public void Fitting_scales_the_outline_into_the_box_keeping_its_proportions(string data, double size,
        string expected)
    {
        Assert.Equal(expected, SvgPathData.FitXaml(data, size));
    }

    /// <summary>The icons' circles (the clock, the magnifier, the cog's ring): two arcs, a close, then the next stroke.</summary>
    [Fact]
    public void A_circle_of_two_arcs_becomes_curves_and_the_next_subpath_starts_where_it_says()
    {
        var simplified =
            SvgPathData.Simplify("M1.5,6 A4.5,4.5 0 1 1 10.5,6 A4.5,4.5 0 1 1 1.5,6 Z M6,3.5 L6,6.2 L7.8,7.4");

        Assert.DoesNotContain("A", simplified);
        Assert.StartsWith("M 1.5 6 C ", simplified);
        Assert.Equal(4, simplified.Split(' ').Count(token => token == "C"));
        Assert.EndsWith("Z M 6 3.5 L 6 6.2 L 7.8 7.4", simplified);
    }

    [Fact]
    public void The_sweep_flag_picks_the_side_of_the_arc()
    {
        Assert.Equal("M 0 0 C 0 0.5523 0.4477 1 1 1 C 1.5523 1 2 0.5523 2 0",
            SvgPathData.Simplify("M0 0 A1 1 0 0 0 2 0"));
    }

    [Fact]
    public void An_arc_whose_radius_is_too_small_is_scaled_up_instead_of_breaking()
    {
        var simplified = SvgPathData.Simplify("M0 0 a1 1 0 0 1 3 0");

        Assert.Equal("M 0 0 C 0 -0.8284 0.6716 -1.5 1.5 -1.5 C 2.3284 -1.5 3 -0.8284 3 0", simplified);
    }

    [Theory]
    [InlineData("M0 0 A0 1 0 0 1 2 2", "M 0 0 L 2 2")]
    [InlineData("M1 1 A1 1 0 0 1 1 1 L2 2", "M 1 1 L 2 2")]
    public void Degenerate_arcs_become_lines_or_disappear(string data, string expected)
    {
        Assert.Equal(expected, SvgPathData.Simplify(data));
    }
}