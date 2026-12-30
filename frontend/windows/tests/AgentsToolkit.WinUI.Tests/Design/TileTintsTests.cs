using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

public class TileTintsTests
{
    [Fact]
    public void Every_colour_but_none_has_a_tint_in_both_themes()
    {
        foreach (var color in TileColors.All)
        {
            var light = TileTints.Tint(color, true);
            var dark = TileTints.Tint(color, false);
            Assert.Equal(color == TileColor.None, light is null);
            Assert.Equal(color == TileColor.None, dark is null);
        }
    }
}
