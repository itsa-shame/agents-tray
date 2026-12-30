using System.Runtime.InteropServices;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.WinUI.Platform.Interop;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI;

/// <summary>
///     The entry point (in place of the XAML compiler's): the single-instance check, --show/--exit for a running
///     instance and the icon preview run before WinUI starts, so a second start never builds a window.
/// </summary>
public static partial class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        // This process was started by the user, so it may hand the foreground to the running one.
        if (!Startup.Prepare(args, AppPaths.Default(),
                () => NativeMethods.AllowSetForegroundWindow(NativeMethods.ASFW_ANY)))
            return 0;

        XamlCheckProcessRequirements();
        Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            Start();
        });
        return 0;
    }

    /// <summary>The application object; WinUI keeps it as Application.Current.</summary>
    private static void Start()
    {
        _ = new App();
    }

    [LibraryImport("Microsoft.ui.xaml.dll")]
    private static partial void XamlCheckProcessRequirements();
}
