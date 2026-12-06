using System.Reflection;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.TestEngine.Channel;
using AgentsTray.TestEngine.Helpers;
using AgentsTray.TestEngine.Services;
using AgentsTray.TestEngine.Services.Ui;
using AgentsTray.TestEngine.Storage.Models;
using AgentsTray.UI.Common.Shell;

namespace AgentsTray.TestEngine.Commands;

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
        var windows = Application.Current is null
            ? []
            : await UiThread.RunAsync(() => VisualTree.Windows().Select(item => item.Name).ToList());
        var tray = engine.Services.GetService<TrayController>();
        var loaded = tray is not null && Application.Current is not null && await UiThread.RunAsync(() => tray.HasSnapshot);
        return new
        {
            protocol = ControlServer.ProtocolVersion,
            pid = Environment.ProcessId,
            os = Host.Current.ToString(),
            version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(),
            native = engine.Options.Native,
            artifacts = engine.Options.ArtifactsDir,
            journal = engine.Journal.FilePath,
            started = Application.Current is not null,
            // The first refresh is applied: tiles, the agents in menus, New agent's subscription (TrayController).
            loaded,
            windows
        };
    }

    /// <summary>Asks the app to quit the way a second start with --exit does: over its own instance channel.</summary>
    private static object? Exit(Engine engine)
    {
        var paths = engine.Services.GetRequiredService<AppState>().Paths;
        engine.Journal.Append(new JournalEntry(JournalOrigin.Engine, "shell", "exit"));
        var delivered = new InstanceClient(InstanceTransports.For(Host.Current, paths.InstanceDir))
            .Signal(InstanceMessage.Exit);
        return new { delivered };
    }
}
