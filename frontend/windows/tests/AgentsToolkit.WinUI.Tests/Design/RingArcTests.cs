using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

public class RingArcTests
{
    private const string FirstHalf = "M 10 5 C 12.7614 5 15 7.2386 15 10 C 15 12.7614 12.7614 15 10 15";

    [Theory]
    [InlineData(0)]
    [InlineData(-0.2)]
    [InlineData(double.NaN)]
    public void Nothing_used_draws_nothing(double fraction)
    {
        Assert.Equal("", RingArc.PathData(10, 5, fraction));
    }

    [Fact]
    public void A_quarter_runs_clockwise_from_the_top()
    {
        Assert.Equal("M 10 5 C 12.7614 5 15 7.2386 15 10", RingArc.PathData(10, 5, 0.25));
    }

    [Fact]
    public void Half_ends_at_the_bottom()
    {
        Assert.Equal(FirstHalf, RingArc.PathData(10, 5, 0.5));
    }

    [Fact]
    public void Three_quarters_take_the_large_arc_and_end_on_the_left()
    {
        var data = RingArc.PathData(10, 5, 0.75);

        Assert.StartsWith(FirstHalf, data);
        Assert.EndsWith(" 5 10", data);
        Assert.Equal(3, data.Split(' ').Count(token => token == "C"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.6)]
    public void Full_or_more_closes_the_circle(double fraction)
    {
        Assert.Equal(FirstHalf + " C 7.2386 15 5 12.7614 5 10 C 5 7.2386 7.2386 5 10 5",
            RingArc.PathData(10, 5, fraction));
    }

    [Fact]
    public void A_small_share_is_one_short_curve()
    {
        var data = RingArc.PathData(10, 5, 0.1);

        Assert.StartsWith("M 10 5 C ", data);
        Assert.EndsWith(" 12.9389 5.9549", data);
        Assert.Single(data.Split(' '), token => token == "C");
    }
}