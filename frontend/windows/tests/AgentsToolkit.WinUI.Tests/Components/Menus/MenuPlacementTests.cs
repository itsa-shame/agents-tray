using AgentsToolkit.WinUI.Components.Menus.Helpers;
using AgentsToolkit.WinUI.Components.Menus.Models;

namespace AgentsToolkit.WinUI.Tests.Components.Menus;

public class MenuPlacementTests
{
    private const double Chrome = 10;
    private const double Edge = 8;

    [Fact]
    public void Opens_at_the_pointer_when_it_fits()
    {
        var frame = MenuPlacement.Place(380, 500, 100, 60, 150, 120, Chrome, Edge);

        Assert.Equal(new MenuFrame(100, 60, 160, 130, 120), frame);
        Assert.False(frame.Scrolls(120));
    }

    [Fact]
    public void Goes_left_of_the_pointer_near_the_right_edge()
    {
        var frame = MenuPlacement.Place(380, 500, 350, 60, 150, 120, Chrome, Edge);

        Assert.Equal(190, frame.Left); // its right edge at the pointer
    }

    [Fact]
    public void Stays_inside_when_neither_side_has_room()
    {
        var frame = MenuPlacement.Place(380, 500, 180, 60, 300, 120, Chrome, Edge);

        Assert.Equal(380 - Edge - 310, frame.Left);
    }

    [Fact]
    public void Opens_upward_near_the_bottom()
    {
        var frame = MenuPlacement.Place(380, 500, 100, 450, 150, 120, Chrome, Edge);

        Assert.Equal(450 - 130, frame.Top); // its bottom at the pointer
    }

    [Fact]
    public void A_menu_taller_than_either_side_moves_up_until_it_fits()
    {
        var frame = MenuPlacement.Place(380, 500, 100, 250, 150, 400, Chrome, Edge);

        Assert.Equal(500 - Edge - 410, frame.Top);
        Assert.Equal(410, frame.Height);
        Assert.False(frame.Scrolls(400));
    }

    [Fact]
    public void A_menu_taller_than_the_page_scrolls()
    {
        var frame = MenuPlacement.Place(380, 500, 100, 250, 150, 33 * 32, Chrome, Edge);

        Assert.Equal(Edge, frame.Top);
        Assert.Equal(500 - 2 * Edge, frame.Height);
        Assert.Equal(500 - 2 * Edge - Chrome, frame.ListHeight);
        Assert.True(frame.Scrolls(33 * 32));
    }

    [Fact]
    public void A_wide_menu_takes_the_page_width_at_most()
    {
        var frame = MenuPlacement.Place(380, 500, 100, 60, 900, 120, Chrome, Edge);

        Assert.Equal(Edge, frame.Left);
        Assert.Equal(380 - 2 * Edge, frame.Width);
    }

    [Fact]
    public void A_pointer_outside_the_page_counts_as_its_edge()
    {
        var frame = MenuPlacement.Place(380, 500, -40, -40, 150, 120, Chrome, Edge);

        Assert.Equal(Edge, frame.Left);
        Assert.Equal(Edge, frame.Top);
    }
}