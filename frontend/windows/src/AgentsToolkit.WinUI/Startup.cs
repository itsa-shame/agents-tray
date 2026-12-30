using System.Collections.Concurrent;
using AgentsToolkit.Core.Instance;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Transport;
using AgentsToolkit.WinUI.Design;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI;

/// <summary>
///     Runs first in every head, before the UI starts: decides whether this process becomes the tray
///     app, hands --show/--exit to a running one, and keeps the single-instance lock. The requests on the instance
///     channel go to the handler the tray controller registers once it runs (<see cref="OnMessage" />); the CLI asks the
///     backend, not the app.
/// </summary>
public static class Startup
{
    public static StartupOptions Options { get; private set; } = new(false, false, null, null);

    public static SingleInstance? Instance { get; private set; }

    private static readonly ConcurrentQueue<InstanceMessage> Pending = new();
    private static readonly Requests Relay = new();
    private static Action<InstanceMessage>? _handler;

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

        var transport = LocalTransports.For(paths.InstanceDir);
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

    private sealed class Requests : IInstanceRequests
    {
        public void Deliver(InstanceMessage message)
        {
            Startup.Deliver(message);
        }
    }
}