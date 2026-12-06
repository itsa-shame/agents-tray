using AgentsTray.App.Mac.Shell;
using AgentsTray.UI;
using AgentsTray.UI.Common.Hosting;
using Microsoft.Extensions.Logging;
#if AGENTS_TRAY_TEST_ENGINE
using AgentsTray.TestEngine;
#endif

namespace AgentsTray.App.Mac;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder()
            .UseMauiApp<AgentsTrayApp>()
            .UseAgentsTray(services => new MacShell(services.GetRequiredService<ILoggerFactory>()));
#if AGENTS_TRAY_TEST_ENGINE
        builder.UseTestEngine();
#endif
        return builder.Build();
    }
}
