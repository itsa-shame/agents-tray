using AgentsTray.App.Mac.Shell;
using AgentsTray.UI;
using AgentsTray.UI.Common.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentsTray.App.Mac;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        return MauiApp.CreateBuilder()
            .UseMauiApp<AgentsTrayApp>()
            .UseAgentsTray(services => new MacShell(services.GetRequiredService<ILoggerFactory>()))
            .Build();
    }
}