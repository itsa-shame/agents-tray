using AgentsTray.App.WinUI.Fixes;
using AgentsTray.App.WinUI.Shell;
using AgentsTray.UI;
using AgentsTray.UI.Common.Hosting;
using Microsoft.Extensions.Logging;
#if AGENTS_TRAY_TEST_ENGINE
using AgentsTray.TestEngine;
#endif

namespace AgentsTray.App.WinUI;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MiddleEllipsisLabels.Register();
        var builder = MauiApp.CreateBuilder()
            .UseMauiApp<AgentsTrayApp>()
            .UseAgentsTray(services => new WindowsShell(services.GetRequiredService<ILoggerFactory>()));
#if AGENTS_TRAY_TEST_ENGINE
        builder.UseTestEngine();
#endif
        return builder.Build();
    }
}
