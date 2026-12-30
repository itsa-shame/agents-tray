using AgentsToolkit.WinUI.Common.Shell;
using AgentsToolkit.WinUI.TestEngine.Helpers;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Recording;
using AgentsToolkit.WinUI.TestEngine.Services.Shell;
using AgentsToolkit.WinUI.TestEngine.Services.Ui;
using AgentsToolkit.WinUI.TestEngine.Services.Ui.Models;
using AgentsToolkit.WinUI.TestEngine.Storage;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.TestEngine.Services;

/// <summary>
///     What the commands work with: the options, the journal, the drivable shell and dialogs, and the tray controller
///     once the app has built it. Also the one way an engine action runs: found, checked, done, journaled with the
///     control's properties before and after.
/// </summary>
public sealed class Engine(EngineOptions options, ActionJournal journal, EngineShell shell, EngineDialogs dialogs)
{
    public EngineOptions Options { get; } = options;

    public ActionJournal Journal { get; } = journal;

    public InputRecorder Recorder { get; } = new();

    public EngineShell Shell { get; } = shell;

    public EngineDialogs Dialogs { get; } = dialogs;

    /// <summary>The app's controller; null until the backend answered and the card was built.</summary>
    public ITrayState? Tray { get; set; }

    /// <summary>
    ///     Finds the target, refuses a hidden or disabled one, runs <paramref name="act" /> on it on the UI thread, and
    ///     journals the action; returns the control's properties after it (taken on the next turn of the UI loop, so what
    ///     the action dispatched has run).
    /// </summary>
    public async Task<IReadOnlyDictionary<string, object?>> ActAsync(UiTarget target, string action,
        IReadOnlyDictionary<string, object?> args, Action<DependencyObject> act)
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

    private static void EnsureActionable(DependencyObject element, string action)
    {
        if (!VisualTree.IsShown(element))
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"Cannot {action} {VisualTree.PathOf(element)}: it is hidden.");
        if (element is Control { IsEnabled: false })
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"Cannot {action} {VisualTree.PathOf(element)}: it is disabled.");
    }
}
