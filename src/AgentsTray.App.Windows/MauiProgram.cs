using AgentsTray.App.WinUI.Fixes;
using AgentsTray.App.WinUI.Shell;
using AgentsTray.UI;
using AgentsTray.UI.Common.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentsTray.App.WinUI;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MiddleEllipsisLabels.Register();
        return MauiApp.CreateBuilder()
            .UseMauiApp<AgentsTrayApp>()
            .UseAgentsTray(services => new WindowsShell(services.GetRequiredService<ILoggerFactory>()))
            .Build();
    }
}