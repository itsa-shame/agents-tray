using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Tests;

public class LinuxPlacementTests
{
    private const double Gap = 8;
    private const double Margin = 8;

    /// <summary>A 1920×1080 screen with GNOME's top bar (32 px) and Ubuntu's dock on the left (66 px).</summary>
    private static readonly PixelRect WorkArea = new(66, 32, 1854, 1048);

    [Theory]
    [InlineData("ubuntu:GNOME", "wayland", ":0", null)]
    [InlineData("GNOME", "wayland", ":1", "")]
    [InlineData("gnome-classic:GNOME", "wayland", ":0", null)]
    public void Gnome_on_wayland_with_xwayland_runs_on_x11(string desktop, string session, string display, string? backend) =>
        Assert.True(LinuxPlacement.PrefersX11(desktop, session, display, backend));

    [Theory]
    [InlineData("ubuntu:GNOME", "wayland", null, null)]
    [InlineData("ubuntu:GNOME", "wayland", "", null)]
    [InlineData("ubuntu:GNOME", "wayland", ":0", "wayland")]
    [InlineData("ubuntu:GNOME", "x11", ":0", null)]
    [InlineData("Hyprland", "wayland", ":0", null)]
    [InlineData("KDE", "wayland", ":0", null)]
    [InlineData(null, null, null, null)]
    public void Elsewhere_gtk_picks_its_backend_itself(string? desktop, string? session, string? display, string? backend) =>
        Assert.False(LinuxPlacement.PrefersX11(desktop, session, display, backend));

    [Fact]
    public void The_card_goes_under_the_icon_below_a_top_panel()
    {
        var (x, y) = LinuxPlacement.TopLeft(WorkArea, click: (1712, 16), width: 380, height: 570, Gap, Margin);

        Assert.Equal(1712 - 190, x);
        Assert.Equal(32 + Gap, y);
    }

    [Fact]
    public void Near_the_screen_edge_the_card_stays_inside_the_work_area()
    {
        var (x, _) = LinuxPlacement.TopLeft(WorkArea, click: (1900, 16), width: 380, height: 570, Gap, Margin);

        Assert.Equal(1920 - Margin - 380, x);
    }

    [Fact]
    public void Above_a_bottom_panel_the_card_ends_above_it()
    {
        var bottomPanel = new PixelRect(0, 0, 1920, 1040);

        var (x, y) = LinuxPlacement.TopLeft(bottomPanel, click: (300, 1060), width: 380, height: 570, Gap, Margin);

        Assert.Equal(300 - 190, x);
        Assert.Equal(1040 - Gap - 570, y);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void Without_a_click_the_card_goes_to_the_top_right_corner(int? at)
    {
        (double, double)? click = at is { } value ? (value, value) : null;

        var (x, y) = LinuxPlacement.TopLeft(WorkArea, click, width: 380, height: 570, Gap, Margin);

        Assert.Equal(1920 - Margin - 380, x);
        Assert.Equal(32 + Gap, y);
    }

    [Fact]
    public void Under_a_top_panel_the_card_opens_downward()
    {
        Assert.Equal(CardDirection.Downward, LinuxPlacement.Direction(WorkArea, click: (1712, 16)));
    }

    [Fact]
    public void Above_a_bottom_panel_the_card_opens_upward()
    {
        Assert.Equal(CardDirection.Upward, LinuxPlacement.Direction(new PixelRect(0, 0, 1920, 1040), click: (300, 1060)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void Without_a_click_the_card_opens_downward_from_the_top_right(int? at)
    {
        (double, double)? click = at is { } value ? (value, value) : null;

        Assert.Equal(CardDirection.Downward, LinuxPlacement.Direction(WorkArea, click));
    }

    [Fact]
    public void Without_a_work_area_the_card_opens_downward()
    {
        Assert.Equal(CardDirection.Downward, LinuxPlacement.Direction(workArea: null, click: (300, 1060)));
    }

    [Theory]
    [InlineData(16)]
    [InlineData(1060)]
    public void The_direction_matches_the_side_the_card_is_placed_on(double clickY)
    {
        var area = new PixelRect(0, 32, 1920, 1008);
        var click = (300d, clickY);

        var (_, y) = LinuxPlacement.TopLeft(area, click, width: 380, height: 570, Gap, Margin);
        var direction = LinuxPlacement.Direction(area, click);

        Assert.Equal(direction == CardDirection.Downward ? 32 + Gap : 1040 - Gap - 570, y);
    }

    [Fact]
    public void A_card_taller_than_the_work_area_starts_at_its_top()
    {
        var (_, y) = LinuxPlacement.TopLeft(new PixelRect(0, 0, 1920, 1040), click: (300, 1060), width: 380, height: 2000, Gap, Margin);

        Assert.Equal(Margin, y);
    }
}
