using AgentsTray.Core.Paths;
using AgentsTray.UI.Hosting;
using UIKit;

namespace AgentsTray.App.Mac;

public static class Program
{
    /// <summary>Settles the single instance (and --render-icons) before UIKit starts.</summary>
    public static void Main(string[] args)
    {
        if (!Startup.Prepare(args, AppPaths.Default()))
        {
            return;
        }

        UIApplication.Main(args, null, typeof(AppDelegate));
    }
}
