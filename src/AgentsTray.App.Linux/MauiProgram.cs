using AgentsTray.UI;
using AgentsTray.UI.Hosting;
using Microsoft.Maui.Platforms.Linux.Gtk4.Hosting;

namespace AgentsTray.App.Linux;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder()
            .UseMauiAppLinuxGtk4<AgentsTrayApp>()
            .UseAgentsTray(log => new LinuxShell(log))
            .Build();
}
