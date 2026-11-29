using AgentsTray.UI;
using AgentsTray.UI.Hosting;

namespace AgentsTray.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
#if WINDOWS
        WinUI.MiddleEllipsisLabels.Register();
#endif
        return MauiApp.CreateBuilder()
            .UseMauiApp<AgentsTrayApp>()
#if WINDOWS
            .UseAgentsTray(log => new WinUI.WindowsShell(log))
#elif MACCATALYST
            .UseAgentsTray(log => new Mac.MacShell(log))
#endif
            .Build();
    }
}
