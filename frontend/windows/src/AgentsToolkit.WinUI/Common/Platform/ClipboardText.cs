using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;

namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>Text put on the Windows clipboard (a run's output, an error's detail, a token).</summary>
public static class ClipboardText
{
    /// <summary>False when Windows refused: another program holds the clipboard open.</summary>
    public static bool TrySet(string text)
    {
        return TrySet(text, new ClipboardContentOptions());
    }

    /// <summary>As <see cref="TrySet(string)" />, for what must not stay in the clipboard's history or go to other devices.</summary>
    public static bool TrySetSecret(string text)
    {
        return TrySet(text, new ClipboardContentOptions { IsAllowedInHistory = false, IsRoamable = false });
    }

    private static bool TrySet(string text, ClipboardContentOptions options)
    {
        try
        {
            var package = new DataPackage();
            package.SetText(text);
            return Clipboard.SetContentWithOptions(package, options);
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
