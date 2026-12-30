using AgentsToolkit.TestEngine.Helpers;
using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.TestEngine.Services.Recording;
using AgentsToolkit.TestEngine.Services.Shell;
using AgentsToolkit.TestEngine.Services.Ui;
using AgentsToolkit.TestEngine.Services.Ui.Models;
using AgentsToolkit.TestEngine.Storage;
using AgentsToolkit.TestEngine.Storage.Models;
using AgentsToolkit.UI.Common.Platform;
using AgentsToolkit.UI.Common.Shell;

namespace AgentsToolkit.TestEngine.Services;

/// <summary>
///     What the commands work with: the options, the journal, the input recorder, and the drivable shell and dialogs
///     (resolved when first used: the head builds its shell with the tray controller, after the engine starts). Also the
///     one way an engine action runs: found, checked, done with the recorder quiet, journaled with the control's
///     properties before and after.
/// </summary>
public sealed class Engine(EngineOptions options, ActionJournal journal, InputRecorder recorder, IServiceProvider services)
{
    public EngineOptions Options { get; } = options;

    public ActionJournal Journal { get; } = journal;

    public InputRecorder Recorder { get; } = recorder;

    public EngineShell Shell => (EngineShell)Services.GetRequiredService<IPlatformShell>();

    public EngineDialogs Dialogs => (EngineDialogs)Services.GetRequiredService<IDialogs>();

    public IServiceProvider Services { get; } = services;

    /// <summary>
    ///     Finds the target, refuses a hidden or disabled one, runs <paramref name="act" /> on it on the UI thread, and
    ///     journals the action; returns the control's properties after it (taken on the next turn of the UI loop, so
    ///     what the action dispatched has run).
    /// </summary>
    public async Task<IReadOnlyDictionary<string, object?>> ActAsync(UiTarget target, string action,
        IReadOnlyDictionary<string, object?> args, Action<IVisualTreeElement> act)
    {
        var (element, before) = await UiThread.RunAsync(() =>
        {
            var found = ElementFinder.Find(target);
            EnsureActionable(found, action);
            var props = ElementProps.Of(found);
            using (Recorder.EngineActing())
            {
                act(found);
            }

            return (found, props);
        });
        var after = await UiThread.RunAsync(() => ElementProps.Of(element));
        Journal.Append(new JournalEntry(JournalOrigin.Engine, "action", action, before["window"] as string,
            before["path"] as string, element.GetType().Name, args, before, after));
        return after;
    }

    private static void EnsureActionable(IVisualTreeElement element, string action)
    {
        if (!VisualTree.IsShown(element))
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"Cannot {action} {VisualTree.PathOf(element)}: it is hidden.");
        if (element is VisualElement { IsEnabled: false })
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"Cannot {action} {VisualTree.PathOf(element)}: it is disabled.");
    }
}
