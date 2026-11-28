using AgentsTray.Core.Design;

namespace AgentsTray.Core.Tests.Design;

public class LinuxPanelsTests
{
    [Theory]
    [InlineData("GNOME")]
    [InlineData("ubuntu:GNOME")]
    [InlineData("GNOME-Classic:GNOME")]
    [InlineData("gnome")]
    [InlineData("Unity")]
    public void Gnome_shell_top_bar_is_dark_whatever_the_app_theme(string desktop)
    {
        Assert.False(LinuxPanels.IsLight(desktop, lightApps: true));
        Assert.False(LinuxPanels.IsLight(desktop, lightApps: false));
    }

    [Theory]
    [InlineData("KDE", true)]
    [InlineData("KDE", false)]
    [InlineData("Hyprland", true)]
    [InlineData("Hyprland", false)]
    [InlineData("sway", true)]
    [InlineData("", true)]
    [InlineData(null, false)]
    public void Other_panels_follow_the_app_theme(string? desktop, bool lightApps)
    {
        Assert.Equal(lightApps, LinuxPanels.IsLight(desktop, lightApps));
    }
}
