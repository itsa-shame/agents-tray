using AgentsToolkit.WinUI.Common.Sheets;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Tests.Common.Sheets;

public class SheetSizesTests
{
    private static readonly Size Opening = new(640, 488);
    private static readonly Size Room = new(1000, 700);

    [Fact]
    public void Each_side_grows_by_twice_the_move_so_the_corner_follows_the_pointer()
    {
        var size = SheetSizes.Resized(Opening, new Point(50, 20), Opening, Room);

        Assert.Equal(new Size(740, 528), size);
    }

    [Fact]
    public void The_card_never_gets_smaller_than_it_opens()
    {
        var size = SheetSizes.Resized(new Size(700, 500), new Point(-100, -100), Opening, Room);

        Assert.Equal(Opening, size);
    }

    [Fact]
    public void The_card_stops_at_the_window_s_room()
    {
        var size = SheetSizes.Resized(Opening, new Point(400, 400), Opening, Room);

        Assert.Equal(Room, size);
    }

    [Fact]
    public void A_window_smaller_than_the_opening_size_keeps_the_opening_caps()
    {
        var size = SheetSizes.Resized(new Size(500, 400), new Point(30, 30), Opening, new Size(500, 400));

        Assert.Equal(Opening, size);
    }
}
