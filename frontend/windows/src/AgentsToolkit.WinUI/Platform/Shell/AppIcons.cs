using System.Runtime.InteropServices;
using AgentsToolkit.Domain.Launch.Methods;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Management.Deployment;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace AgentsToolkit.WinUI.Platform.Shell;

/// <summary>
///     The launch methods' own icons, read from the system once per file and kept: a JetBrains IDE's SVG as it is, an
///     executable's icon through the shell's thumbnail, Windows Terminal's from its package (its wt.exe is an app execution
///     alias, which has no icon of its own). Null when there is none: the caller draws its glyph. UI thread only.
/// </summary>
internal static class AppIcons
{
    private const uint PixelSize = 32;
    private const string TerminalFamily = "Microsoft.WindowsTerminal_8wekyb3d8bbwe";

    private static readonly Dictionary<string, Task<ImageSource?>> Loaded = new(StringComparer.OrdinalIgnoreCase);

    public static Task<ImageSource?> For(LaunchApp app)
    {
        var key = app.Id == LaunchAppIds.WindowsTerminal ? TerminalFamily : app.Icon;
        if (key is null) return Task.FromResult<ImageSource?>(null);

        if (!Loaded.TryGetValue(key, out var load))
        {
            load = app.Id == LaunchAppIds.WindowsTerminal ? PackageLogoAsync(TerminalFamily, app.Icon) : FileAsync(key);
            Loaded[key] = load;
        }

        return load;
    }

    private static async Task<ImageSource?> FileAsync(string path)
    {
        try
        {
            if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
                return new SvgImageSource(new Uri(path))
                    { RasterizePixelWidth = PixelSize, RasterizePixelHeight = PixelSize };

            var file = await StorageFile.GetFileFromPathAsync(path);
            using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, PixelSize,
                ThumbnailOptions.ResizeThumbnail);
            var image = new BitmapImage();
            await image.SetSourceAsync(thumbnail);
            return image;
        }
        catch (Exception error) when (error is COMException or IOException or UnauthorizedAccessException
                                          or ArgumentException or UriFormatException)
        {
            return null;
        }
    }

    /// <summary>The package's logo (its install folder is readable, not listable); else the file's own icon.</summary>
    private static async Task<ImageSource?> PackageLogoAsync(string family, string? fallback)
    {
        try
        {
            var package = new PackageManager().FindPackagesForUser("", family).FirstOrDefault();
            if (package?.Logo is { IsFile: true } logo)
            {
                var file = await StorageFile.GetFileFromPathAsync(logo.LocalPath);
                using var stream = await file.OpenReadAsync();
                var image = new BitmapImage { DecodePixelWidth = (int)PixelSize };
                await image.SetSourceAsync(stream);
                return image;
            }
        }
        catch (Exception error) when (error is COMException or IOException or UnauthorizedAccessException
                                          or ArgumentException)
        {
            // No package to read: the file's icon, if any.
        }

        return fallback is null ? null : await FileAsync(fallback);
    }
}
