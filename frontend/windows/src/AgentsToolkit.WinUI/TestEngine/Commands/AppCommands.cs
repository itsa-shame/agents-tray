using System.Reflection;
using AgentsToolkit.Core.Instance;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Transport;
using AgentsToolkit.WinUI.TestEngine.Channel;
using AgentsToolkit.WinUI.TestEngine.Helpers;
using AgentsToolkit.WinUI.TestEngine.Services;
using AgentsToolkit.WinUI.TestEngine.Services.Ui;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;

namespace AgentsToolkit.WinUI.TestEngine.Commands;

/// <summary>The app as a whole: <c>hello</c>, <c>note</c>, <c>exit</c>.</summary>
public static class AppCommands
{
    public static void Register(CommandTable table, Engine engine)
    {
        table
            .Add("hello", async (_, _) => await HelloAsync(engine))
            .Add("note", (p, _) => Task.FromResult<object?>(engine.Journal.Append(new JournalEntry(
                JournalOrigin.Engine, "note", p.String("text")))))
            .Add("exit", (_, _) => Task.FromResult(Exit(engine)));
    }

    private static async Task<object?> HelloAsync(Engine engine)
    {
        var windows = await UiThread.RunAsync(() => VisualTree.Windows().Select(item => item.Name).ToList());
        var tray = engine.Tray;
        var loaded = tray is not null && await UiThread.RunAsync(() => tray.HasSnapshot);
        return new
        {
            protocol = ControlServer.ProtocolVersion,
            pid = Environment.ProcessId,
            os = Host.Current.ToString(),
            version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(),
            native = engine.Options.Native,
            artifacts = engine.Options.ArtifactsDir,
            journal = engine.Journal.FilePath,
            started = true,
            // The first refresh is applied: tiles, the agents in menus, New agent's subscription (TrayController).
            loaded,
            windows
        };
    }

    /// <summary>Asks the app to quit the way a second start with --exit does: over its own instance channel.</summary>
    private static object? Exit(Engine engine)
    {
        var paths = AppPaths.Default();
        engine.Journal.Append(new JournalEntry(JournalOrigin.Engine, "shell", "exit"));
        var delivered = new InstanceClient(LocalTransports.For(paths.InstanceDir)).Signal(InstanceMessage.Exit);
        return new { delivered };
    }
}
