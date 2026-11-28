using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Tests;

public class MenuBarPlacementTests
{
    // A 1512 × 982 screen with a 37 pt menu bar (a notched display) and the Dock at the bottom (AppKit: y up).
    private static readonly ScreenRect Visible = new(0, 80, 1512, 865);
    private static readonly ScreenRect Icon = new(1200, 945, 30, 37);

    [Fact]
    public void The_panel_is_centred_under_the_icon_a_gap_below_the_menu_bar()
    {
        var (x, top) = MenuBarPlacement.TopLeft(Visible, Icon, width: 293, gap: 6, margin: 8);

        Assert.Equal(1215 - 146.5, x);
        Assert.Equal(945 - 6, top);
    }

    [Fact]
    public void Near_the_right_edge_the_panel_stays_a_margin_inside_the_screen()
    {
        var icon = Icon with { X = 1490 };

        var (x, _) = MenuBarPlacement.TopLeft(Visible, icon, width: 293, gap: 6, margin: 8);

        Assert.Equal(1512 - 8 - 293, x);
    }

    [Fact]
    public void Near_the_left_edge_the_panel_stays_a_margin_inside_the_screen()
    {
        var icon = Icon with { X = 20 };

        var (x, _) = MenuBarPlacement.TopLeft(Visible, icon, width: 293, gap: 6, margin: 8);

        Assert.Equal(8, x);
    }

    [Fact]
    public void A_screen_to_the_left_of_the_primary_one_has_negative_coordinates()
    {
        var visible = new ScreenRect(-1920, 0, 1920, 1055);
        var icon = new ScreenRect(-300, 1055, 24, 25);

        var (x, top) = MenuBarPlacement.TopLeft(visible, icon, width: 293, gap: 6, margin: 8);

        Assert.Equal(-288 - 146.5, x);
        Assert.Equal(1049, top);
    }

    [Fact]
    public void Without_the_icon_the_panel_goes_to_the_right_end_under_the_menu_bar()
    {
        var (x, top) = MenuBarPlacement.TopLeft(Visible, icon: null, width: 293, gap: 6, margin: 8);

        Assert.Equal(1512 - 8 - 293, x);
        Assert.Equal(945 - 6, top);
    }

    [Fact]
    public void An_icon_frame_that_reaches_below_the_visible_frame_sets_the_top()
    {
        var icon = Icon with { Y = 930 };

        var (_, top) = MenuBarPlacement.TopLeft(Visible, icon, width: 293, gap: 6, margin: 8);

        Assert.Equal(924, top);
    }

    [Fact]
    public void A_panel_wider_than_the_screen_starts_at_the_left_margin()
    {
        var (x, _) = MenuBarPlacement.TopLeft(new ScreenRect(0, 0, 200, 800), Icon, width: 293, gap: 6, margin: 8);

        Assert.Equal(8, x);
    }

    [Fact]
    public void The_tallest_panel_fits_between_the_menu_bar_and_the_dock_in_the_apps_own_points()
    {
        // 945 - 6 - (80 + 8) = 851 AppKit points; the iPad idiom draws 0.77 of a point per app point.
        Assert.Equal(851, MenuBarPlacement.MaxHeight(Visible, Icon, gap: 6, margin: 8, appKitPerPoint: 1));
        Assert.Equal(851 / 0.77, MenuBarPlacement.MaxHeight(Visible, Icon, gap: 6, margin: 8, appKitPerPoint: 0.77), 6);
    }

    [Fact]
    public void The_scale_is_measured_from_the_window_when_it_makes_sense()
    {
        Assert.Equal(292.6 / 380, MenuBarPlacement.AppKitPerPoint(appKitWidth: 292.6, appWidth: 380, macIdiom: false), 6);
        Assert.Equal(1, MenuBarPlacement.AppKitPerPoint(appKitWidth: 380, appWidth: 380, macIdiom: false));
    }

    [Fact]
    public void Without_a_sensible_measurement_the_scale_is_the_idioms()
    {
        Assert.Equal(MenuBarPlacement.PadIdiomScale, MenuBarPlacement.AppKitPerPoint(appKitWidth: 0, appWidth: 380, macIdiom: false));
        Assert.Equal(1, MenuBarPlacement.AppKitPerPoint(appKitWidth: 0, appWidth: 0, macIdiom: true));
        Assert.Equal(MenuBarPlacement.PadIdiomScale, MenuBarPlacement.AppKitPerPoint(appKitWidth: 5000, appWidth: 380, macIdiom: false));
        Assert.Equal(MenuBarPlacement.PadIdiomScale, MenuBarPlacement.AppKitPerPoint(appKitWidth: double.NaN, appWidth: 380, macIdiom: false));
    }
}
