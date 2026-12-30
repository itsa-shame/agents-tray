namespace AgentsToolkit.WinUI.Design;

public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    public Rgba WithAlpha(byte alpha)
    {
        return this with { A = alpha };
    }
}