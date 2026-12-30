namespace AgentsToolkit.UI.Common;

/// <summary>
///     A PNG of a window's page or of one control, as the platform renders it: the app's <c>--screenshots</c> run and the
///     test engine's <c>screenshot</c> take theirs this way.
/// </summary>
public static class ElementCapture
{
    /// <summary>Saves the capture to <paramref name="path" />, making its folder as needed; returns the path.</summary>
    /// <exception cref="InvalidOperationException">The platform returned no screenshot.</exception>
    public static async Task<string> SaveAsync(VisualElement element, string path)
    {
        var shot = await element.CaptureAsync()
                   ?? throw new InvalidOperationException("The platform returned no screenshot.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await using var file = File.Create(path);
        await shot.CopyToAsync(file);
        return path;
    }
}
