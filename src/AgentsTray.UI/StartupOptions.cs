using AgentsTray.Core.Services.Launch.Helpers;

namespace AgentsTray.UI;

/// <summary>Command-line switches of the tray app.</summary>
/// <param name="ShowCard">--show: open the card right away (a second start sends this to the running app).</param>
/// <param name="ScreenshotFolder">--screenshots &lt;folder&gt;: render the card with made-up data into PNGs and quit.</param>
/// <param name="RequestAutomation">
///     --request-automation (macOS, from deploy-macos.sh or by hand): ask once whether the app may control
///     Terminal (and iTerm2), log the answer and quit; no card, no single instance.
/// </param>
public sealed record StartupOptions(
    bool ShowCard,
    bool Exit,
    string? ScreenshotFolder,
    string? IconFolder,
    bool RequestAutomation = false)
{
    public bool IsScreenshotRun => ScreenshotFolder is not null;

    public static StartupOptions Parse(IReadOnlyList<string> args)
    {
        string? ValueAfter(string name)
        {
            for (var i = 0; i < args.Count - 1; i++)
                if (args[i] == name)
                    return Path.GetFullPath(args[i + 1]);

            return null;
        }

        return new StartupOptions(args.Contains("--show"), args.Contains("--exit"), ValueAfter("--screenshots"),
            ValueAfter("--render-icons"),
            args.Contains(AutomationConsent.Switch));
    }
}