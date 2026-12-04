using AgentsTray.App.Linux.Fixes;
using AgentsTray.App.Linux.Shell;
using AgentsTray.UI;
using AgentsTray.UI.Common.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Platforms.Linux.Gtk4.Hosting;
#if AGENTS_TRAY_TEST_ENGINE
using AgentsTray.TestEngine;
#endif

namespace AgentsTray.App.Linux;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Gaps of the GTK4 backend (maui-labs preview) the card depends on; see AGENTS.md "Traps found".
        GtkGestureBridge.Register();
        LinuxQuit.Register();
        LabelLineBreaks.Register();
        var builder = MauiApp.CreateBuilder()
            .UseMauiAppLinuxGtk4<AgentsTrayApp>()
            .UseAgentsTray(services => new LinuxShell(services.GetRequiredService<ILoggerFactory>()))
            .ConfigureMauiHandlers(handlers => handlers.AddHandler<Border, SizedBorderHandler>());
#if AGENTS_TRAY_TEST_ENGINE
        builder.UseTestEngine();
#endif
        return builder.Build();
    }
}