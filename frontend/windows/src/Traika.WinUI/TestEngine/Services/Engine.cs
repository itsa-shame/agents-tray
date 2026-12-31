using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Common.Shell;
using Traika.WinUI.TestEngine.Helpers;
using Traika.WinUI.TestEngine.Services.Models;
using Traika.WinUI.TestEngine.Services.Recording;
using Traika.WinUI.TestEngine.Services.Shell;
using Traika.WinUI.TestEngine.Services.Ui;
using Traika.WinUI.TestEngine.Services.Ui.Models;
using Traika.WinUI.TestEngine.Storage;
using Traika.WinUI.TestEngine.Storage.Models;

namespace Traika.WinUI.TestEngine.Services;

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
