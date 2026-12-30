using System.Runtime.CompilerServices;
using AgentsToolkit.TestEngine.Services.Ui;
using AgentsToolkit.TestEngine.Storage;
using AgentsToolkit.TestEngine.Storage.Models;

namespace AgentsToolkit.TestEngine.Services.Recording;

/// <summary>
///     Journals a person's input on the app's controls: taps (each tap recognizer's Tapped), typed text (TextChanged, old
///     and new), switches and check boxes, as their elements join the visual tree of a window and until they leave it;
///     and the windows themselves, opened (the first time the app shows one, <see cref="AttachWindow" />) and closed.
///     While the engine acts (<see cref="EngineActing" />) no input is journaled here: the engine writes the fuller entry
///     itself. UI thread only.
/// </summary>
public sealed class InputRecorder(ActionJournal journal)
{
    private readonly ConditionalWeakTable<Element, Hooks> _hooked = new();
    private readonly ConditionalWeakTable<Window, object> _windows = new();
    private Application? _app;
    private int _engineDepth;

    /// <summary>Attaches to the application's windows so far; later ones come through <see cref="AttachWindow" />.</summary>
    public void Attach(Application app)
    {
        if (_app is not null) return;

        _app = app;
        app.DescendantAdded += (_, e) => Hook(e.Element);
        app.DescendantRemoved += (_, e) => Unhook(e.Element);
        foreach (var window in app.Windows) AttachWindow(window);
    }

    /// <summary>
    ///     Hooks a window the app shows and everything in it, now and as it changes; journals it as opened the first
    ///     time. The engine's shell calls it for the card and every panel window, since MAUI tells no one about a new
    ///     window.
    /// </summary>
    public void AttachWindow(Window window)
    {
        if (_windows.TryGetValue(window, out _)) return;

        _windows.Add(window, new object());
        Hook(window);
        window.DescendantAdded += (_, e) => Hook(e.Element);
        window.DescendantRemoved += (_, e) => Unhook(e.Element);
        foreach (var element in VisualTree.Descendants(window).OfType<Element>()) Hook(element);
        journal.Append(new JournalEntry(JournalOrigin.App, "window", "opened", VisualTree.WindowName(window)));
    }

    /// <summary>Marks the engine's own action until the result is disposed (nested actions allowed).</summary>
    public IDisposable EngineActing()
    {
        _engineDepth++;
        return new Scope(() => _engineDepth--);
    }

    private void Hook(Element element)
    {
        if (_hooked.TryGetValue(element, out _)) return;

        var hooks = new Hooks(element, this);
        _hooked.Add(element, hooks);
        hooks.Attach();
    }

    private void Unhook(Element element)
    {
        if (!_hooked.TryGetValue(element, out var hooks)) return;

        hooks.Detach();
        _hooked.Remove(element);
    }

    private void Write(Element element, string action, IReadOnlyDictionary<string, object?>? args = null,
        IReadOnlyDictionary<string, object?>? before = null)
    {
        if (element is Window closing)
        {
            // The app's doing, whoever asked for it: journaled during the engine's actions too.
            journal.Append(new JournalEntry(JournalOrigin.App, "window", action, VisualTree.WindowName(closing)));
            return;
        }

        if (_engineDepth > 0) return;

        var window = VisualTree.WindowOf(element);
        journal.Append(new JournalEntry(JournalOrigin.User, "action", action,
            window is null ? null : VisualTree.WindowName(window), VisualTree.PathOf(element), element.GetType().Name,
            args, before, ElementProps.Of(element)));
    }

    /// <summary>The handlers one element got, kept to take them off again.</summary>
    private sealed class Hooks(Element element, InputRecorder recorder)
    {
        private readonly List<Action> _detach = [];

        public void Attach()
        {
            switch (element)
            {
                case Window window:
                    On(() => window.Destroying += Destroying, () => window.Destroying -= Destroying);
                    break;
                case InputView input:
                    On(() => input.TextChanged += TextChanged, () => input.TextChanged -= TextChanged);
                    break;
                case Switch toggle:
                    On(() => toggle.Toggled += Toggled, () => toggle.Toggled -= Toggled);
                    break;
                case CheckBox box:
                    On(() => box.CheckedChanged += CheckedChanged, () => box.CheckedChanged -= CheckedChanged);
                    break;
            }

            if (element is not View view) return;

            foreach (var tap in view.GestureRecognizers.OfType<TapGestureRecognizer>())
                On(() => tap.Tapped += Tapped, () => tap.Tapped -= Tapped);
        }

        public void Detach()
        {
            foreach (var detach in _detach) detach();
            _detach.Clear();
        }

        private void On(Action attach, Action detach)
        {
            attach();
            _detach.Add(detach);
        }

        private void Destroying(object? sender, EventArgs e)
        {
            recorder.Write(element, "closed");
        }

        private void TextChanged(object? sender, TextChangedEventArgs e)
        {
            recorder.Write(element, "fill", new Dictionary<string, object?> { ["text"] = e.NewTextValue },
                new Dictionary<string, object?> { ["text"] = e.OldTextValue });
        }

        private void Toggled(object? sender, ToggledEventArgs e)
        {
            recorder.Write(element, "toggle", new Dictionary<string, object?> { ["value"] = e.Value });
        }

        private void CheckedChanged(object? sender, CheckedChangedEventArgs e)
        {
            recorder.Write(element, "toggle", new Dictionary<string, object?> { ["value"] = e.Value });
        }

        private void Tapped(object? sender, TappedEventArgs e)
        {
            var target = TargetOf(element);
            var button = e.Buttons == ButtonsMask.Secondary ? "secondary" : "primary";
            var taps = (sender as TapGestureRecognizer)?.NumberOfTapsRequired ?? 1;
            recorder.Write(target, "click", new Dictionary<string, object?> { ["button"] = button, ["taps"] = taps });
        }

        /// <summary>A tap on an unnamed part (CardButton's chrome) belongs to the nearest identified control above it.</summary>
        private static Element TargetOf(Element part)
        {
            for (Element? current = part; current is not null and not Window; current = current.Parent)
                if (!string.IsNullOrEmpty(current.AutomationId))
                    return current;

            return part;
        }
    }

    private sealed class Scope(Action dispose) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            dispose();
        }
    }
}
