using AgentsToolkit.TestEngine.Channel;
using AgentsToolkit.TestEngine.Commands;
using AgentsToolkit.TestEngine.Helpers;
using AgentsToolkit.TestEngine.Services;
using AgentsToolkit.TestEngine.Services.Recording;
using AgentsToolkit.TestEngine.Storage.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.TestEngine;

/// <summary>
///     Opens the control channel while the app is built (MAUI runs its initialize services then), and attaches the input
///     recorder once the application exists. A channel that cannot open stops the app: a test build started for a test
///     must not run undriven.
/// </summary>
public sealed class EngineStarter : IMauiInitializeService
{
    private static readonly TimeSpan AppPoll = TimeSpan.FromMilliseconds(50);
    private ControlServer? _server;

    public void Initialize(IServiceProvider services)
    {
        var engine = services.GetRequiredService<Engine>();
        var logger = services.GetRequiredService<ILogger<EngineStarter>>();
        var commands = new CommandTable();
        AppCommands.Register(commands, engine);
        UiCommands.Register(commands, engine);
        ShellCommands.Register(commands, engine);

        _server = new ControlServer(engine.Options.ControlDir, commands, engine.Journal, logger);
        _server.Start();
        engine.Journal.Append(new JournalEntry(JournalOrigin.App, "shell", "engine-started",
            Args: new Dictionary<string, object?> { ["address"] = _server.Address, ["native"] = engine.Options.Native }));
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            _server.Dispose();
            engine.Journal.Dispose();
        };
        _ = AttachWhenStartedAsync(engine.Recorder, logger);
    }

    private static async Task AttachWhenStartedAsync(InputRecorder recorder, ILogger logger)
    {
        try
        {
            while (Application.Current is null) await Task.Delay(AppPoll);

            var app = Application.Current;
            await UiThread.RunAsync(() => recorder.Attach(app));
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            logger.LogError(error, "test engine: could not attach the input recorder");
        }
    }
}
