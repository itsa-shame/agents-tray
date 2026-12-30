using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Common.Shell;
using AgentsToolkit.WinUI.TestEngine.Channel;
using AgentsToolkit.WinUI.TestEngine.Commands;
using AgentsToolkit.WinUI.TestEngine.Helpers;
using AgentsToolkit.WinUI.TestEngine.Services;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Shell;
using AgentsToolkit.WinUI.TestEngine.Storage;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;

namespace AgentsToolkit.WinUI.TestEngine;

/// <summary>
///     The end-to-end harness's engine (docs/testing/harness) in a test build (<c>-p:TestEngine=true</c>) started with
///     <c>--ui-test-control</c>: it wraps the shell and the dialogs so it can drive and journal them, opens its JSON-RPC
///     channel and announces it in the control folder. The same methods, locators, window names and journal as the MAUI
///     client's engine, so the specs run unchanged. A channel that cannot open stops the app: a test build started for a
///     test must not run undriven.
/// </summary>
internal sealed class EngineHost : IDisposable
{
    private readonly Engine _engine;
    private readonly ControlServer _server;

    private EngineHost(Engine engine, ControlServer server)
    {
        _engine = engine;
        _server = server;
    }

    public IPlatformShell Shell => _engine.Shell;

    public IDialogs Dialogs => _engine.Dialogs;

    public void Dispose()
    {
        _server.Dispose();
        _engine.Journal.Dispose();
    }

    /// <summary>The engine for this start, or null without <c>--ui-test-control</c>.</summary>
    public static EngineHost? TryStart(IPlatformShell shell, IDialogs dialogs, ILoggerFactory loggers, DispatcherQueue ui)
    {
        if (EngineOptions.Parse(Environment.GetCommandLineArgs()) is not { } options) return null;

        UiThread.Attach(ui);
        var journal = new ActionJournal(options.ArtifactsDir, loggers.CreateLogger<ActionJournal>());
        var engine = new Engine(options, journal, new EngineShell(shell, journal, options.Native),
            new EngineDialogs(dialogs, journal, options.Native));
        var commands = new CommandTable();
        AppCommands.Register(commands, engine);
        UiCommands.Register(commands, engine);
        ShellCommands.Register(commands, engine);

        var server = new ControlServer(options.ControlDir, commands, journal, loggers.CreateLogger<EngineHost>());
        server.Start();
        journal.Append(new JournalEntry(JournalOrigin.App, "shell", "engine-started",
            Args: new Dictionary<string, object?> { ["address"] = server.Address, ["native"] = options.Native }));
        OpenWindows.Changed += (_, change) => journal.Append(new JournalEntry(JournalOrigin.App, "window",
            change.Opened ? "opened" : "closed", change.Name));
        var host = new EngineHost(engine, server);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => host.Dispose();
        return host;
    }

    /// <summary>The app's controller is built: the engine reads its state and journals its windows.</summary>
    public void Attach(ITrayState tray)
    {
        _engine.Tray = tray;
        tray.WindowEvent += (_, action) => _engine.Shell.NoteWindow(action);
    }
}
