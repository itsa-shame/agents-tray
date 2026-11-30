using AgentsTray.App.WinUI.Interop;
using AgentsTray.Core.Paths;
using AgentsTray.UI.Hosting;
using Microsoft.UI.Xaml;

namespace AgentsTray.App.WinUI;

/// <summary>The WinUI entry point: settles the single instance before the UI starts.</summary>
public partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // This process was started by the user, so it may hand the foreground to the running one.
        if (!Startup.Prepare(Environment.GetCommandLineArgs().Skip(1).ToList(), AppPaths.Default(),
                () => NativeMethods.AllowSetForegroundWindow(NativeMethods.ASFW_ANY)))
        {
            Environment.Exit(0);
            return;
        }

        base.OnLaunched(args);
    }
}