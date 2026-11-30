using System.Collections.Concurrent;
using AgentsTray.Core.Design;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;

namespace AgentsTray.UI.Hosting;

/// <summary>Command-line switches of the tray app.</summary>
/// <param name="ShowCard">--show: open the card right away (a second start sends this to the running app).</param>
/// <param name="ScreenshotFolder">--screenshots &lt;folder&gt;: render the card with made-up data into PNGs and quit.</param>
/// <param name="RequestAutomation">--request-automation (macOS, from deploy-macos.sh or by hand): ask once whether the app may control
/// Terminal (and iTerm2), log the answer and quit; no card, no single instance.</param>
public sealed record StartupOptions(bool ShowCard, bool Exit, string? ScreenshotFolder, string? IconFolder, bool RequestAutomation = false)
{
    public bool IsScreenshotRun => ScreenshotFolder is not null;

    public static StartupOptions Parse(IReadOnlyList<string> args)
    {
        string? ValueAfter(string name)
        {
            for (var i = 0; i < args.Count - 1; i++)
            {
                if (args[i] == name)
                {
                    return Path.GetFullPath(args[i + 1]);
                }
            }

            return null;
        }

        return new StartupOptions(args.Contains("--show"), args.Contains("--exit"), ValueAfter("--screenshots"), ValueAfter("--render-icons"),
            args.Contains(AutomationConsent.Switch));
    }
}

/// <summary>
/// Runs first in every head, before the UI starts: decides whether this process becomes the tray
/// app, hands --show/--exit to a running one, and keeps the single-instance lock.
/// </summary>
public static class Startup
{
    private static readonly ConcurrentQueue<InstanceMessage> Pending = new();
    private static Action<InstanceMessage>? _handler;

    public static StartupOptions Options { get; private set; } = new(false, false, null, null);

    public static SingleInstance? Instance { get; private set; }

    /// <summary>
    /// False when this process should quit at once: it asked for the Automation permission, rendered icons, or another
    /// instance runs and was told what to do. <paramref name="beforeSignal"/> runs before a running instance is signalled
    /// (Windows lets that one take the foreground). <paramref name="requestAutomation"/> is the head's --request-automation
    /// (macOS only; elsewhere the switch just quits).
    /// </summary>
    public static bool Prepare(IReadOnlyList<string> args, AppPaths paths, Action? beforeSignal = null, Action? requestAutomation = null)
    {
        Options = StartupOptions.Parse(args);
        if (Options.RequestAutomation)
        {
            // Before the single instance: it works while the app runs, and it never shows the card.
            requestAutomation?.Invoke();
            return false;
        }

        if (Options.IconFolder is { } iconFolder)
        {
            IconPreview.Save(iconFolder);
            return false;
        }

        if (Options.IsScreenshotRun)
        {
            return true;
        }

        Instance = SingleInstance.TryAcquire(paths.InstanceDir, Deliver);
        if (Instance is null)
        {
            beforeSignal?.Invoke();
            SingleInstance.Signal(paths.InstanceDir, Options.Exit ? InstanceMessage.Exit : InstanceMessage.Show);
            return false;
        }

        if (Options.Exit)
        {
            // Nothing was running; nothing to stop.
            Release();
            return false;
        }

        return true;
    }

    /// <summary>Receives --show/--exit from later starts, including those that arrived before the UI was ready. Called on a thread-pool thread.</summary>
    public static void OnMessage(Action<InstanceMessage> handler)
    {
        _handler = handler;
        while (Pending.TryDequeue(out var message))
        {
            handler(message);
        }
    }

    public static void Release()
    {
        Instance?.Dispose();
        Instance = null;
    }

    private static void Deliver(InstanceMessage message)
    {
        if (_handler is { } handler)
        {
            handler(message);
        }
        else
        {
            Pending.Enqueue(message);
        }
    }
}
