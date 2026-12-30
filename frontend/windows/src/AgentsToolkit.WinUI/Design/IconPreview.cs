namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     Development aid (<c>--render-icons &lt;folder&gt;</c>, also part of <c>--screenshots</c>): every tray
///     icon state at the usual tray sizes on light and dark panels, enlarged, in one PNG.
/// </summary>
public static class IconPreview
{
    public const string FileName = "tray-icons.png";
    private const int Zoom = 8;
    private const int Gap = 4;
    private static readonly int[] Sizes = [16, 24, 32];

    /// <summary>The counts, then the tick the motion is shown at.</summary>
    private static readonly (int Sessions, int Working, int Waiting, int Finished, bool Template, int Tick)[] States =
    [
        (0, 0, 0, 0, false, 0), (3, 0, 0, 0, false, 0), (3, 1, 0, 0, false, 0), (3, 1, 0, 0, false, 8),
        (3, 1, 0, 0, false, 9), (3, 0, 1, 0, false, 4), (12, 2, 1, 0, false, 0), (3, 0, 0, 1, false, 0),
        (2, 0, 0, 0, true, 0), (2, 1, 0, 0, true, 0)
    ];

    private static readonly Rgba AccentOnLight = new(0x00, 0x5F, 0xB8);
    private static readonly Rgba AccentOnDark = new(0x99, 0xEB, 0xFF);

    public static IconBitmap Render()
    {
        var cell = Sizes.Max() * Zoom + Gap * 2;
        var width = cell * States.Length;
        var height = cell * Sizes.Length * 2;
        var pixels = new byte[width * height * 4];
        for (var theme = 0; theme < 2; theme++)
        {
            var light = theme == 0;
            var background = light ? (byte)0xEE : (byte)0x1C;
            Fill(pixels, width, theme * height / 2, height / 2, background);
            for (var row = 0; row < Sizes.Length; row++)
            for (var column = 0; column < States.Length; column++)
            {
                var (sessions, working, waiting, finished, template, tick) = States[column];
                var facts = new TrayIconState(Sizes[row], sessions, working, light,
                    light ? AccentOnLight : AccentOnDark, template && light) { Waiting = waiting, Finished = finished };
                var icon = TrayIconRaster.Render(TrayAnimation.At(facts, tick));
                Blit(pixels, width, icon, column * cell + Gap, (theme * Sizes.Length + row) * cell + Gap);
            }
        }

        return new IconBitmap(width, height, pixels);
    }

    public static string Save(string folder)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FileName);
        File.WriteAllBytes(path, PngEncoder.Encode(Render()));
        return path;
    }

    private static void Fill(byte[] pixels, int width, int top, int rows, byte gray)
    {
        for (var i = top * width * 4; i < (top + rows) * width * 4; i += 4)
        {
            pixels[i] = pixels[i + 1] = pixels[i + 2] = gray;
            pixels[i + 3] = 255;
        }
    }

    /// <summary>Draws the icon enlarged with nearest-neighbour pixels, blended over the background.</summary>
    private static void Blit(byte[] pixels, int width, IconBitmap icon, int left, int top)
    {
        for (var y = 0; y < icon.Height * Zoom; y++)
        for (var x = 0; x < icon.Width * Zoom; x++)
        {
            var color = icon.Pixel(x / Zoom, y / Zoom);
            var alpha = color.A / 255.0;
            var offset = ((top + y) * width + left + x) * 4;
            pixels[offset] = Blend(color.R, pixels[offset], alpha);
            pixels[offset + 1] = Blend(color.G, pixels[offset + 1], alpha);
            pixels[offset + 2] = Blend(color.B, pixels[offset + 2], alpha);
        }
    }

    private static byte Blend(byte top, byte bottom, double alpha)
    {
        return (byte)Math.Round(top * alpha + bottom * (1 - alpha));
    }
}