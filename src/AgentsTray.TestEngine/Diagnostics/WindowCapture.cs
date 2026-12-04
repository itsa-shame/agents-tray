using AgentsTray.TestEngine.Channel;

namespace AgentsTray.TestEngine.Diagnostics;

/// <summary>A PNG of a window's page or of one control, the way the app's --screenshots run takes them.</summary>
public static class WindowCapture
{
    /// <summary>Saves the capture to <paramref name="path" /> (folders made as needed) and returns the path.</summary>
    public static async Task<string> SaveAsync(VisualElement element, string path)
    {
        var shot = await element.CaptureAsync()
                   ?? throw new EngineException(RpcErrorCodes.WrongState, "The platform returned no screenshot.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await using var file = File.Create(path);
        await shot.CopyToAsync(file);
        return path;
    }
}
