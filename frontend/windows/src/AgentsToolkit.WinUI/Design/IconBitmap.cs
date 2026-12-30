namespace AgentsToolkit.WinUI.Design;

/// <summary>Straight (not premultiplied) RGBA pixels, rows top to bottom.</summary>
public sealed record IconBitmap(int Width, int Height, byte[] Rgba)
{
    public Rgba Pixel(int x, int y)
    {
        var i = (y * Width + x) * 4;
        return new Rgba(Rgba[i], Rgba[i + 1], Rgba[i + 2], Rgba[i + 3]);
    }

    /// <summary>B, G, R, A per pixel (Windows icons).</summary>
    public byte[] ToBgra()
    {
        return Swizzle(2, 1, 0, 3);
    }

    /// <summary>A, R, G, B per pixel, i.e. ARGB32 in network byte order (StatusNotifierItem IconPixmap).</summary>
    public byte[] ToArgbBigEndian()
    {
        return Swizzle(3, 0, 1, 2);
    }

    private byte[] Swizzle(int first, int second, int third, int fourth)
    {
        var result = new byte[Rgba.Length];
        for (var i = 0; i < Rgba.Length; i += 4)
        {
            result[i] = Rgba[i + first];
            result[i + 1] = Rgba[i + second];
            result[i + 2] = Rgba[i + third];
            result[i + 3] = Rgba[i + fourth];
        }

        return result;
    }
}