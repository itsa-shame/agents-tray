using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;

namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>Text put on the Windows clipboard (a run's output, an error's detail).</summary>
public static class ClipboardText
{
    /// <summary>False when Windows refused: another program holds the clipboard open.</summary>
    public static bool TrySet(string text)
    {
        try
        {
            var package = new DataPackage();
            package.SetText(text);
            Clipboard.SetContent(package);
            return true;
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
