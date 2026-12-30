using System.Buffers.Binary;
using System.Text;
using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

public class TrayIconRasterTests
{
    private static readonly Rgba Accent = new(0x00, 0x5F, 0xB8);

    private static int InkInDisc(IconBitmap icon, double center, double radius)
    {
        return Enumerable.Range(0, icon.Width).SelectMany(x => Enumerable.Range(0, icon.Height).Select(y => (x, y)))
            .Count(p => Math.Pow(p.x + 0.5 - center, 2) + Math.Pow(p.y + 0.5 - (icon.Width - center), 2) <=
                        radius * radius
                        && icon.Pixel(p.x, p.y).A > 128);
    }

    [Fact]
    public void The_mark_has_a_face_cut_out_of_a_solid_head_and_antenna_balls()
    {
        Assert.True(RobotMark.Contains(8, 14.2)); // head, below the mouth
        Assert.False(RobotMark.Contains(5.5, 9.8)); // left eye
        Assert.False(RobotMark.Contains(10.5, 9.8)); // right eye
        Assert.False(RobotMark.Contains(8, 12.9)); // mouth
        Assert.True(RobotMark.Contains(8, 9.8)); // between the eyes
        Assert.True(RobotMark.Contains(2.8, 2.4)); // left ball
        Assert.True(RobotMark.Contains(4.2, 5.5)); // left stem
        Assert.False(RobotMark.Contains(8, 4)); // between the antennas
        Assert.False(RobotMark.Contains(0.5, 15.5)); // outside the rounded corner
        Assert.StartsWith("F1 ", RobotMark.PathData);
    }

    [Fact]
    public void Without_sessions_the_icon_is_the_mark_in_the_panel_contrast_colour()
    {
        var dark = TrayIconRaster.Render(new TrayIconState(32, 0, 0, false, Accent));
        var light = TrayIconRaster.Render(new TrayIconState(32, 0, 0, true, Accent));

        Assert.Equal(new Rgba(255, 255, 255), dark.Pixel(16, 28));
        Assert.Equal(new Rgba(0x1B, 0x1B, 0x1B), light.Pixel(16, 28));
        Assert.Equal(0, dark.Pixel(11, 19).A); // the left eye stays a hole
        Assert.Equal(0, dark.Pixel(16, 8).A);
        Assert.Equal(255, dark.Pixel(26, 4).A); // the right ball
    }

    [Fact]
    public void A_window_icon_draws_the_mark_in_its_own_colour()
    {
        var mark = new Rgba(0x4C, 0xC2, 0xFF);

        var icon = TrayIconRaster.Render(new TrayIconState(32, 0, 0, true, Accent, Mark: mark));

        Assert.Equal(mark, icon.Pixel(16, 28));
        Assert.Equal(0, icon.Pixel(11, 19).A);
    }

    [Fact]
    public void A_working_session_gives_an_accent_badge_with_a_transparent_ring_around_it()
    {
        var icon = TrayIconRaster.Render(new TrayIconState(32, 3, 1, false, Accent));
        var diameter = Math.Round(32 * TrayIconRaster.BadgeScale);
        var center = 32 - diameter / 2;

        var fill = icon.Pixel((int)center, 2); // above the digit, well inside the disc
        Assert.Equal(Accent, fill);
        Assert.Equal(0, icon.Pixel((int)center, (int)(diameter + 0.5)).A); // the ring just below the badge
        Assert.Contains(Enumerable.Range(0, 32),
            x => icon.Pixel(x, (int)(diameter / 2)) == new Rgba(255, 255, 255)); // the digit
    }

    [Fact]
    public void Waiting_sessions_give_a_grey_badge_and_more_than_nine_read_9_plus()
    {
        var icon = TrayIconRaster.Render(new TrayIconState(24, 12, 0, true, Accent));
        var diameter = Math.Round(24 * TrayIconRaster.BadgeScale);

        Assert.Equal(new Rgba(0x6B, 0x6B, 0x6B), icon.Pixel((int)(24 - diameter / 2), (int)(diameter * 0.12)));
        Assert.Equal("9+", TrayIconRaster.BadgeLabel(12));
        Assert.Equal("7", TrayIconRaster.BadgeLabel(7));
    }

    [Theory]
    [InlineData(1, 0, false, 0xFF, 0xB9, 0x00)]
    [InlineData(1, 1, true, 0xE0, 0x7A, 0x00)]
    [InlineData(0, 1, false, 0x6C, 0xD9, 0x7E)]
    [InlineData(0, 1, true, 0x0F, 0x8A, 0x3C)]
    public void The_lamp_on_the_left_antenna_is_yellow_for_a_waiting_session_and_green_for_a_finished_one(int waiting,
        int finished, bool light, byte r, byte g, byte b)
    {
        var icon = TrayIconRaster.Render(new TrayIconState(32, 3, 0, light, Accent)
        {
            Waiting = waiting, Finished = finished, Face = RobotFace.Neutral, Lamp = 0.2
        });

        Assert.Equal(new Rgba(r, g, b), icon.Pixel(6, 6));
        Assert.Contains(Enumerable.Range(10, 6), y => icon.Pixel(6, y).A == 0); // the ring under the lamp
    }

    [Fact]
    public void Each_face_cuts_its_own_eyes_out_of_the_head()
    {
        Assert.False(RobotMark.Contains(5, 10.5, RobotFace.Neutral)); // a flat eye
        Assert.True(RobotMark.Contains(5, 12, RobotFace.Neutral));
        Assert.True(RobotMark.Contains(5, 11, RobotFace.Surprised)); // a small pupil
        Assert.False(RobotMark.Contains(5, 12.6, RobotFace.Surprised)); // in a wide eye
        Assert.False(RobotMark.Contains(8, 13.6, RobotFace.Surprised)); // over an open mouth
        Assert.True(RobotMark.Contains(5, 12, RobotFace.EyesDown));
        Assert.False(RobotMark.Contains(5, 10, RobotFace.EyesDown));
        Assert.True(RobotMark.Contains(5, 10.4, RobotFace.EyesUp));
        Assert.False(RobotMark.Contains(5, 12.5, RobotFace.EyesUp));
        Assert.True(RobotMark.Contains(4, 12, RobotFace.EyesLeft));
        Assert.False(RobotMark.Contains(6.5, 12, RobotFace.EyesLeft));
        Assert.True(RobotMark.Contains(12, 12, RobotFace.EyesRight));
        Assert.True(RobotMark.Contains(2.8, 2.4, RobotFace.EyesUp)); // the antennas stay
    }

    [Fact]
    public void A_template_icon_is_black_with_a_hollow_badge_while_sessions_wait()
    {
        var waiting = TrayIconRaster.Render(new TrayIconState(36, 2, 0, false, Accent, true));
        var working = TrayIconRaster.Render(new TrayIconState(36, 2, 1, false, Accent, true));
        var diameter = Math.Round(36 * TrayIconRaster.BadgeScale);
        var center = 36 - diameter / 2;

        Assert.All(Enumerable.Range(0, 36), i => Assert.Equal(0, waiting.Pixel(i, 35).R));
        // Inside the ring a waiting badge has only the digit; a working one is a disc with the digit cut out.
        Assert.True(InkInDisc(working, center, 5.5) > InkInDisc(waiting, center, 5.5) + 10);
    }

    [Fact]
    public void The_preview_shows_every_state_on_light_and_dark_panels()
    {
        using var dir = new TempDir();

        var path = IconPreview.Save(dir.Combine("icons"));
        var preview = IconPreview.Render();

        Assert.True(File.Exists(path));
        Assert.Equal(IconPreview.FileName, Path.GetFileName(path));
        Assert.Equal(new Rgba(0xEE, 0xEE, 0xEE), preview.Pixel(preview.Width - 1, 1));
        Assert.Equal(new Rgba(0x1C, 0x1C, 0x1C), preview.Pixel(preview.Width - 1, preview.Height - 1));
    }

    [Fact]
    public void Pixels_convert_for_windows_and_status_notifier_hosts()
    {
        var bitmap = new IconBitmap(1, 1, [1, 2, 3, 4]);

        Assert.Equal([3, 2, 1, 4], bitmap.ToBgra());
        Assert.Equal([4, 1, 2, 3], bitmap.ToArgbBigEndian());
    }

    [Fact]
    public void Png_has_the_signature_the_size_and_valid_chunks()
    {
        var png = PngEncoder.Encode(TrayIconRaster.Render(new TrayIconState(20, 1, 1, false, Accent)));

        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], png[..8]);
        Assert.Equal("IHDR", Encoding.ASCII.GetString(png, 12, 4));
        Assert.Equal(20, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(20, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        Assert.Equal("IEND", Encoding.ASCII.GetString(png, png.Length - 8, 4));
        // The CRC of IEND with no data is a known constant.
        Assert.Equal(0xAE426082u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(png.Length - 4)));
    }
}