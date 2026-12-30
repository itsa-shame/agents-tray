using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.TestEngine.Channel;
using AgentsToolkit.WinUI.TestEngine.Helpers;
using AgentsToolkit.WinUI.TestEngine.Services;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Shell;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;
using AgentsToolkit.WinUI.Common.Shell;
using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.TestEngine.Commands;

/// <summary>
///     The native parts the engine stands in for: <c>tray.activate</c>, <c>tray.menu</c>, <c>tray.state</c>,
///     <c>tray.invoke</c>, <c>hotkey.press</c>, <c>hotkey.record</c>, <c>picker.answer</c>, <c>dialog.answer</c>, <c>pending</c>.
/// </summary>
public static class ShellCommands
{
    /// <summary>How long a tray menu request waits for the app's menu (a Linux panel waits as long).</summary>
    private static readonly TimeSpan TrayMenuWait = TimeSpan.FromSeconds(1);

    public static void Register(CommandTable table, Engine engine)
    {
        table
            .Add("tray.activate", async (_, _) =>
            {
                await UiThread.RunAsync(() => engine.Shell.ActivateTray());
                return null;
            })
            .Add("tray.menu", async (_, _) => await TrayMenuAsync(engine))
            .Add("tray.state", async (_, _) => await TrayStateAsync(engine))
            .Add("tray.invoke", async (p, _) => await TrayInvokeAsync(engine, p))
            .Add("hotkey.press", async (p, _) => await HotkeyPressAsync(engine, p))
            .Add("hotkey.record", (p, _) => Task.FromResult(HotkeyRecord(engine, p)))
            .Add("picker.answer", (p, _) =>
                Task.FromResult<object?>(new { delivered = engine.Shell.Folders.Answer(p.OptionalString("folder")) }))
            .Add("dialog.answer", (p, _) =>
                Task.FromResult<object?>(new { delivered = engine.Dialogs.Answers.Answer(p.String("button")) }))
            .Add("pending", (_, _) => Task.FromResult<object?>(new
            {
                dialog = engine.Dialogs.Answers.Waiting,
                picker = engine.Shell.Folders.Waiting,
                hotkey = engine.Shell.Chords.Waiting
            }));
    }

    /// <summary>A right click on the tray icon; answers the menu the app showed (within a second, as a panel waits).</summary>
    private static async Task<object?> TrayMenuAsync(Engine engine)
    {
        var menu = await UiThread.RunAsync(() => engine.Shell.RequestTrayMenuAsync(TrayMenuWait));
        return menu is null
            ? throw new EngineException(RpcErrorCodes.WrongState, "The app showed no tray menu.")
            : MenuData.Of(menu);
    }

    /// <summary>
    ///     What the tray icon shows: its tooltip, the sessions it counts (the working, the waiting ones, those whose turn
    ///     ended unseen), the badge's label (null without one), the face, the lamp's colour (null without a lamp), and
    ///     whether the icon handed to the tray is the one drawn for that state.
    /// </summary>
    private static async Task<object?> TrayStateAsync(Engine engine)
    {
        var tray = engine.Tray ?? throw new EngineException(RpcErrorCodes.WrongState, "The app has no tray yet.");
        return await UiThread.RunAsync(() =>
        {
            var state = tray.IconState
                        ?? throw new EngineException(RpcErrorCodes.WrongState, "The tray icon is not shown yet.");
            var shown = engine.Shell.TrayIcon;
            return new
            {
                tooltip = engine.Shell.TrayTooltip,
                sessions = state.Sessions,
                working = state.Working,
                waiting = state.Waiting,
                finished = state.Finished,
                face = FaceName(state.Face),
                lamp = state.Lamp <= 0 ? null : state.Waiting > 0 ? "yellow" : "green",
                badge = state.Sessions > 0 ? TrayIconRaster.BadgeLabel(state.Sessions) : null,
                drawn = shown is not null && shown.Rgba.AsSpan().SequenceEqual(TrayIconRaster.Render(state).Rgba)
            };
        });
    }

    /// <summary>The face's name for a test: the frames of the rolling eyes are one face.</summary>
    private static string FaceName(RobotFace face)
    {
        return face switch
        {
            RobotFace.Mark => "mark",
            RobotFace.Neutral => "neutral",
            RobotFace.Surprised => "surprised",
            _ => "rolling"
        };
    }

    /// <summary>Chooses an entry of the tray menu last shown by its texts (<c>{"path": ["Language", "Русский"]}</c>).</summary>
    private static async Task<object?> TrayInvokeAsync(Engine engine, RpcParams p)
    {
        var path = p.Strings("path");
        await UiThread.RunAsync(() =>
        {
            var menu = engine.Shell.LastTrayMenu
                       ?? throw new EngineException(RpcErrorCodes.WrongState, "No tray menu was shown; call tray.menu.");
            var command = MenuData.Find(menu, path);
            engine.Journal.Append(new JournalEntry(JournalOrigin.Engine, "menu", "chosen",
                Args: new Dictionary<string, object?> { ["menu"] = "tray", ["path"] = path }));
            using (engine.Recorder.EngineActing())
            {
                command.Run();
            }
        });
        return null;
    }

    private static async Task<object?> HotkeyPressAsync(Engine engine, RpcParams p)
    {
        var name = p.String("action");
        if (!Enum.TryParse<HotkeyAction>(name, true, out var action))
            throw EngineException.BadParams(
                $"'action' must be one of {string.Join(", ", Enum.GetNames<HotkeyAction>())}, not '{name}'.");

        await UiThread.RunAsync(() => engine.Shell.PressHotkey(action));
        return null;
    }

    /// <summary>
    ///     The chord a shortcut recording gets: <c>{"modifiers": "Control, Alt", "key": "K"}</c>, or <c>{"cancel": true}</c>.
    /// </summary>
    private static object? HotkeyRecord(Engine engine, RpcParams p)
    {
        if (p.OptionalBool("cancel") == true) return new { delivered = engine.Shell.Chords.Answer(null) };

        var modifiersText = p.OptionalString("modifiers") ?? "None";
        if (!Enum.TryParse<HotkeyModifiers>(modifiersText, true, out var modifiers))
            throw EngineException.BadParams(
                $"'modifiers' must be a combination of {string.Join(", ", Enum.GetNames<HotkeyModifiers>())}.");

        var chord = new KeyChord(modifiers, p.OptionalString("key"));
        return new { delivered = engine.Shell.Chords.Answer(chord) };
    }
}
