using AgentsToolkit.TestEngine.Channel;
using AgentsToolkit.TestEngine.Commands.Models;
using AgentsToolkit.TestEngine.Helpers;
using AgentsToolkit.TestEngine.Services;
using AgentsToolkit.TestEngine.Services.Diagnostics;
using AgentsToolkit.TestEngine.Services.Diagnostics.Models;
using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.TestEngine.Services.Ui;
using AgentsToolkit.TestEngine.Services.Ui.Models;
using AgentsToolkit.UI.Common;

namespace AgentsToolkit.TestEngine.Commands;

/// <summary>
///     The controls: <c>windows</c>, <c>query</c>, <c>queryAll</c>, <c>tree</c>, <c>click</c>, <c>hover</c>,
///     <c>fill</c>, <c>toggle</c>, <c>select</c>, <c>waitFor</c>, <c>screenshot</c>.
/// </summary>
public static class UiCommands
{
    private const int DefaultTimeoutMs = 5000;
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    public static void Register(CommandTable table, Engine engine)
    {
        table
            .Add("windows", async (_, _) => await UiThread.RunAsync(Windows))
            .Add("query", async (p, _) => await UiThread.RunAsync(() => Query(p.Target())))
            .Add("queryAll", async (p, _) => await UiThread.RunAsync(() => QueryAll(p.Target())))
            .Add("tree", async (p, _) => await UiThread.RunAsync(() => Tree(p)))
            .Add("click", async (p, _) => await ClickAsync(engine, p))
            .Add("hover", async (p, _) => await HoverAsync(engine, p))
            .Add("fill", async (p, _) => await FillAsync(engine, p))
            .Add("toggle", async (p, _) => await ToggleAsync(engine, p))
            .Add("select", async (p, _) => await SelectAsync(engine, p))
            .Add("waitFor", async (p, token) => await WaitForAsync(p, token))
            .Add("screenshot", async (p, _) => await ScreenshotAsync(engine, p));
    }

    private static object Windows()
    {
        return VisualTree.Windows().Select(item => new
        {
            name = item.Name,
            title = item.Window.Title,
            page = item.Window.Page?.GetType().Name,
            width = item.Window.Width,
            height = item.Window.Height
        }).ToList();
    }

    private static object? Query(UiTarget target)
    {
        return ElementFinder.FindOne(target) is { } element ? ElementProps.Of(element) : null;
    }

    private static object QueryAll(UiTarget target)
    {
        return ElementFinder.FindAll(target).Select(ElementProps.Of).ToList();
    }

    private static object? Tree(RpcParams p)
    {
        var options = p.OptionalBool("hidden") == true ? TreeDumpOptions.Full : TreeDumpOptions.Shown;
        if (p.OptionalString("window") is null && p.Raw.TryGetProperty("target", out _))
            return TreeDump.Of(ElementFinder.Find(p.Target()), options);

        var window = p.OptionalString("window");
        return VisualTree.Windows()
            .Where(item => window is null || item.Name == window)
            .ToDictionary(item => item.Name, item => TreeDump.Of(item.Window, options));
    }

    private static Task<IReadOnlyDictionary<string, object?>> ClickAsync(Engine engine, RpcParams p)
    {
        var button = p.OptionalString("button") switch
        {
            null or "primary" => ButtonsMask.Primary,
            "secondary" => ButtonsMask.Secondary,
            var other => throw EngineException.BadParams($"'button' must be primary or secondary, not '{other}'.")
        };
        var taps = p.Int("taps", 1);
        if (taps is < 1 or > 2) throw EngineException.BadParams("'taps' must be 1 or 2.");

        var args = new Dictionary<string, object?>
            { ["button"] = button == ButtonsMask.Secondary ? "secondary" : "primary", ["taps"] = taps };
        return engine.ActAsync(p.Target(), "click", args, element => Taps.Tap(element, button, taps));
    }

    /// <summary>The pointer over the control (<c>{"leave": true}</c>: away from it), as a mouse resting on it.</summary>
    private static Task<IReadOnlyDictionary<string, object?>> HoverAsync(Engine engine, RpcParams p)
    {
        var leave = p.OptionalBool("leave") == true;
        var args = new Dictionary<string, object?> { ["leave"] = leave };
        return engine.ActAsync(p.Target(), "hover", args, element => Hovers.Hover(element, leave));
    }

    private static Task<IReadOnlyDictionary<string, object?>> FillAsync(Engine engine, RpcParams p)
    {
        var text = p.String("text");
        var submit = p.OptionalBool("submit") == true;
        var args = new Dictionary<string, object?> { ["text"] = text, ["submit"] = submit };
        return engine.ActAsync(p.Target(), "fill", args, element => Inputs.Fill(element, text, submit));
    }

    private static Task<IReadOnlyDictionary<string, object?>> ToggleAsync(Engine engine, RpcParams p)
    {
        var value = p.OptionalBool("value");
        var args = new Dictionary<string, object?> { ["value"] = value };
        return engine.ActAsync(p.Target(), "toggle", args, element => Inputs.Toggle(element, value));
    }

    private static async Task<IReadOnlyDictionary<string, object?>> SelectAsync(Engine engine, RpcParams p)
    {
        var value = p.String("value");
        var target = p.Target();
        var args = new Dictionary<string, object?> { ["value"] = value };
        var after = await engine.ActAsync(target, "select", args, element => Selects.Open(element, value));
        if (after["type"] as string == nameof(Picker)) return after;

        // A select drawn by the app: its list is open now; the option's row is tapped like a person would.
        var window = target.Window ?? after["window"] as string;
        await engine.ActAsync(new UiTarget(window, [Selects.OptionId(value)]), "click",
            new Dictionary<string, object?> { ["button"] = "primary", ["taps"] = 1, ["option"] = value },
            option => Taps.Tap(option, ButtonsMask.Primary, 1));
        return await UiThread.RunAsync(() => ElementProps.Of(ElementFinder.Find(target)));
    }

    /// <summary>
    ///     Waits until the target meets the <see cref="WaitCondition" />; answers the control's properties (null for
    ///     detached / hidden by absence).
    /// </summary>
    private static async Task<object?> WaitForAsync(RpcParams p, CancellationToken cancellationToken)
    {
        var target = p.Target();
        var condition = WaitCondition.From(p);
        var timeout = TimeSpan.FromMilliseconds(p.Int("timeoutMs", DefaultTimeoutMs));
        var deadline = DateTime.UtcNow + timeout;
        WaitCheck last;
        do
        {
            last = await UiThread.RunAsync(() => WaitCheck.Of(target, condition));
            if (last.Done) return last.Props;

            await Task.Delay(PollInterval, cancellationToken);
        } while (DateTime.UtcNow < deadline);

        throw new EngineException(RpcErrorCodes.Timeout,
            $"{target} did not become {condition.Describe()} within {timeout.TotalMilliseconds} ms.",
            new { last = last.Props });
    }

    private static async Task<object> ScreenshotAsync(Engine engine, RpcParams p)
    {
        var name = p.OptionalString("name") ?? $"shot-{DateTime.UtcNow:HHmmss-fff}";
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw EngineException.BadParams("'name' must be a plain file name.");

        var path = Path.Combine(engine.Options.ArtifactsDir, "screenshots", name + ".png");
        var element = await UiThread.RunAsync(() => CaptureTarget(p));
        try
        {
            var saved = await UiThread.RunAsync(() => ElementCapture.SaveAsync(element, path));
            return new { path = saved };
        }
        catch (InvalidOperationException error)
        {
            throw new EngineException(RpcErrorCodes.WrongState, error.Message);
        }
    }

    private static VisualElement CaptureTarget(RpcParams p)
    {
        if (p.Raw.TryGetProperty("target", out _))
            return ElementFinder.Find(p.Target()) as VisualElement
                   ?? throw new EngineException(RpcErrorCodes.NotActionable, "Only a visual control can be captured.");

        var name = p.String("window");
        var window = VisualTree.Windows().FirstOrDefault(item => item.Name == name).Window
                     ?? throw new EngineException(RpcErrorCodes.NotFound, $"No window '{name}'.");
        return window.Page ?? throw new EngineException(RpcErrorCodes.WrongState, $"The window '{name}' has no page.");
    }
}
