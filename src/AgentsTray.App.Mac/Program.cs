using AgentsTray.App.Mac.Setup;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.UI.Hosting;
using UIKit;

namespace AgentsTray.App.Mac;

public static class Program
{
    /// <summary>Settles the single instance (and --render-icons, --request-automation) before UIKit starts.</summary>
    public static void Main(string[] args)
    {
        var paths = AppPaths.Default();
        if (!Startup.Prepare(args, paths,
                requestAutomation: () => AutomationRequest.Run(paths, AutomationConsent.AnswersFile(args)))) return;

        UIApplication.Main(args, null, typeof(AppDelegate));
    }
}