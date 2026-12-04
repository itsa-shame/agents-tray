using System.Collections.Concurrent;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Launch;
using AgentsTray.UI.Design;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Hosting;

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

/// <summary>
///     Runs first in every head, before the UI starts: decides whether this process becomes the tray
///     app, hands --show/--exit to a running one, and keeps the single-instance lock. The requests on the instance
///     channel go to the handlers the tray controller registers once it runs (<see cref="OnMessage" />,
///     <see cref="AnswerLaunches" />).
/// </summary>
public static class Startup
{
    public static StartupOptions Options { get; private set; } = new(false, false, null, null);

    public static SingleInstance? Instance { get; private set; }

    private static readonly ConcurrentQueue<InstanceMessage> Pending = new();
    private static readonly Requests Relay = new();
    private static Action<InstanceMessage>? _handler;
    private static volatile LaunchAnswers? _launches;

    /// <summary>
    ///     False when this process should quit at once: it asked for the Automation permission, rendered icons, or another
    ///     instance runs and was told what to do. <paramref name="beforeSignal" /> runs before a running instance is signalled
    ///     (Windows lets that one take the foreground). <paramref name="requestAutomation" /> is the head's
    ///     --request-automation
    ///     (macOS only; elsewhere the switch just quits).
    /// </summary>
    public static bool Prepare(IReadOnlyList<string> args, AppPaths paths, Action? beforeSignal = null,
        Action? requestAutomation = null)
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

        if (Options.IsScreenshotRun) return true;

        var transport = InstanceTransports.For(Host.Current, paths.InstanceDir);
        Instance = SingleInstance.TryAcquire(paths.InstanceDir, transport, Relay);
        if (Instance is null)
        {
            beforeSignal?.Invoke();
            new InstanceClient(transport).Signal(Options.Exit ? InstanceMessage.Exit : InstanceMessage.Show);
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

    /// <summary>
    ///     Receives --show/--exit from later starts, including those that arrived before the UI was ready. Called on a
    ///     thread-pool thread.
    /// </summary>
    public static void OnMessage(Action<InstanceMessage> handler)
    {
        _handler = handler;
        while (Pending.TryDequeue(out var message)) handler(message);
    }

    /// <summary>
    ///     Answers the CLI's questions about a launch from here on (until then it reads the database). Called on a
    ///     thread-pool thread; <paramref name="answer" /> reads the state in use, and what it throws is logged.
    /// </summary>
    public static void AnswerLaunches(Func<LaunchQuery, LaunchSettings> answer, ILogger logger)
    {
        _launches = new LaunchAnswers(answer, logger);
    }

    public static void Release()
    {
        Instance?.Dispose();
        Instance = null;
    }

    private static void Deliver(InstanceMessage message)
    {
        if (_handler is { } handler)
            handler(message);
        else
            Pending.Enqueue(message);
    }

    private sealed record LaunchAnswers(Func<LaunchQuery, LaunchSettings> Answer, ILogger Logger);

    private sealed class Requests : IInstanceRequests
    {
        public void Deliver(InstanceMessage message)
        {
            Startup.Deliver(message);
        }

        public LaunchSettings? Answer(LaunchQuery query)
        {
            if (_launches is not { } launches) return null;

            try
            {
                return launches.Answer(query);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                launches.Logger.LogError(error, "launch: could not answer the CLI about {Agent} {Account}",
                    query.Agent, query.AccountId);
                return null;
            }
        }
    }
}