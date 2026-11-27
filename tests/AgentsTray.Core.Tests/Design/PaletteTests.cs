using AgentsTray.Core.Design;

namespace AgentsTray.Core.Tests.Design;

public class PaletteTests
{
    [Fact]
    public void Reads_the_dwm_accent_as_abgr()
    {
        Assert.Equal(new Rgba(0x12, 0x34, 0x56), Palette.FromAbgr(0xFF563412));
        Assert.Null(Palette.FromAbgr(0));
        Assert.Null(Palette.FromAbgr(null));
    }

    [Fact]
    public void Light_and_dark_tokens_match_the_rainmeter_design_code()
    {
        var light = Palette.For(light: true, transparency: true, accent: null);
        var dark = Palette.For(light: false, transparency: false, accent: null);

        Assert.True(light.IsLight);
        Assert.True(light.UseAcrylic);
        Assert.Equal(new Rgba(249, 249, 249, 40), light.SurfaceFill);
        Assert.Equal(new Rgba(0, 0, 0, 228), light.TextPrimary);
        Assert.Equal(new Rgba(0, 0, 0, 24), light.TrackFill);
        Assert.Equal(new Rgba(196, 43, 28), light.Critical);

        Assert.False(dark.IsLight);
        Assert.False(dark.UseAcrylic);
        Assert.Equal(new Rgba(44, 44, 44, 242), dark.SurfaceFill);
        Assert.Equal(new Rgba(255, 255, 255, 197), dark.TextSecondary);
        Assert.Equal(new Rgba(0, 0, 0), dark.TextOnAccent);
    }

    [Fact]
    public void Accent_shades_follow_the_windows_palette_and_soften_toward_the_surface()
    {
        var blue = new Rgba(0, 120, 212);
        var light = Palette.For(light: true, transparency: true, accent: blue);
        var dark = Palette.For(light: false, transparency: true, accent: blue);

        Assert.Equal(blue, light.AccentBase);
        Assert.True(Luma(light.AccentFill) < Luma(Palette.Mix(blue, new Rgba(255, 255, 255), Palette.AccentSoftness)));
        Assert.True(Luma(dark.AccentFill) > Luma(blue));
        Assert.True(Luma(light.AccentText) < Luma(light.AccentFill));
        Assert.Equal(230, light.AccentFillHover.A);
        Assert.Equal(64, light.AccentArea.A);
    }

    [Fact]
    public void The_selection_is_the_accent_fill_let_through_the_surface()
    {
        var blue = new Rgba(0, 120, 212);
        foreach (var light in new[] { true, false })
        {
            var colors = Palette.For(light, transparency: false, accent: blue);
            Assert.Equal(colors.AccentFill.WithAlpha(96), colors.SelectionFill);
        }
    }

    [Fact]
    public void Shade_and_mix_stay_in_range()
    {
        var c = new Rgba(10, 200, 30);
        Assert.Equal(new Rgba(255, 255, 255), Palette.Shade(c, 1));
        Assert.Equal(new Rgba(0, 0, 0), Palette.Shade(c, -1));
        Assert.Equal(c, Palette.Mix(c, new Rgba(0, 0, 0), 0));
        Assert.Equal(new Rgba(0, 0, 0), Palette.Mix(c, new Rgba(0, 0, 0), 2));
        Assert.Equal(new Rgba(128, 128, 128), Palette.Shade(new Rgba(128, 128, 128), 0));
    }

    private static double Luma(Rgba c) => 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;
}
