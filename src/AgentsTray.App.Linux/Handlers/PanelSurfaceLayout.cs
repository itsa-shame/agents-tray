using System.Diagnostics;
using System.Runtime.CompilerServices;
using AgentsTray.Core.Logging;

namespace AgentsTray.App.Linux.Handlers;

/// <summary>
/// Keeps a panel window's content (the settings) laid out after a change inside it that does not resize the window: the
/// GTK4 backend lays a page's content out only when the window's size changes, so a page of the settings that was hidden
/// at the first layout and shown later kept no sizes at all (every label at the top left, a word per line). After any
/// change inside it the content is measured and arranged again at its current size, as <see cref="CardSurfaceLayout"/>
/// does for the card; the window stays resizable, so its size is not taken over.
/// <para>
/// A content that keeps invalidating itself would be laid out forever, each pass feeding the next (two query boxes bound to
/// one Query did that until the app hung): more than <see cref="BurstLimit"/> passes within <see cref="BurstWindow"/> stop
/// the passes until the content has been quiet that long, the log says so, and one pass follows, so the layout is not left
/// stale. The log then names the elements that invalidated their measure most often in that burst (an ancestor counts each
/// change below it too, so the deepest busy one is the source).
/// </para>
/// </summary>
internal sealed class PanelSurfaceLayout(FileLog log)
{
    /// <summary>A feedback loop ran about a thousand passes a second; typing in the history asks for a few dozen.</summary>
    private const int BurstLimit = 200;
    private static readonly TimeSpan BurstWindow = TimeSpan.FromSeconds(2);

    private readonly ConditionalWeakTable<View, Watcher> _watched = [];

    public void Watch(Window window)
    {
        if (window.Page is ContentPage { Content: View surface } && !_watched.TryGetValue(surface, out _))
        {
            _watched.Add(surface, new Watcher(surface, window.Title ?? "", log));
        }
    }

    private sealed class Watcher
    {
        /// <summary>Passes in a row that changes during a pass may ask for (new rows bound while measured), at most.</summary>
        private const int MaxPassesInARow = 3;

        private readonly View _surface;
        private readonly string _name;
        private readonly FileLog _log;
        private const int BusiestLogged = 8;
        private const int TextShown = 24;

        private readonly ConditionalWeakTable<VisualElement, string> _tracked = [];
        private readonly Dictionary<string, int> _invalidations = [];
        private readonly Stopwatch _burst = new();
        private readonly Stopwatch _sinceHalt = new();
        private bool _queued;
        private bool _running;
        private bool _invalidatedWhileRunning;
        private int _passesInARow;
        private int _burstPasses;
        private bool _halted;

        public Watcher(View surface, string name, FileLog log)
        {
            _surface = surface;
            _name = name;
            _log = log;
            foreach (var element in surface.GetVisualTreeDescendants())
            {
                Track(element, Depth(element));
            }

            surface.DescendantAdded += (_, e) => Track(e.Element, Depth(e.Element));
            AddedChildLayout.Watch(surface);
            surface.MeasureInvalidated += (_, _) =>
            {
                if (_running)
                {
                    // A row made or bound while the pass measured it (a breadcrumb's text) needs one more pass.
                    _invalidatedWhileRunning = true;
                    return;
                }

                if (_halted)
                {
                    if (_sinceHalt.Elapsed < BurstWindow)
                    {
                        _sinceHalt.Restart();
                        return;
                    }

                    _halted = false;
                }

                _passesInARow = 0;
                Queue();
            };
        }

        /// <summary>Counts <paramref name="element"/>'s measure invalidations by a short description (type, depth, text).</summary>
        private void Track(object element, int depth)
        {
            if (element is not VisualElement visual || _tracked.TryGetValue(visual, out _))
            {
                return;
            }

            _tracked.Add(visual, "");
            visual.MeasureInvalidated += (_, _) =>
            {
                var key = Describe(visual, depth);
                _invalidations[key] = _invalidations.GetValueOrDefault(key) + 1;
            };
        }

        private static int Depth(object element)
        {
            var depth = 0;
            for (var parent = (element as Element)?.Parent; parent is not null; parent = parent.Parent)
            {
                depth++;
            }

            return depth;
        }

        private static string Describe(VisualElement visual, int depth)
        {
            var text = visual switch
            {
                Label label => label.Text,
                Entry entry => entry.Text,
                _ => null,
            };
            var shown = text is null ? "" : $" \"{(text.Length > TextShown ? text[..TextShown] + "…" : text)}\"";
            return $"{visual.GetType().Name}@{depth}{shown}";
        }

        private void Queue()
        {
            if (_queued)
            {
                return;
            }

            _queued = true;
            _surface.Dispatcher.Dispatch(() =>
            {
                _queued = false;
                Relayout();
                if (_invalidatedWhileRunning && ++_passesInARow < MaxPassesInARow && !_halted)
                {
                    Queue();
                }

                _invalidatedWhileRunning = false;
            });
        }

        private void Relayout()
        {
            var frame = _surface.Frame;
            if (frame.Width <= 0 || frame.Height <= 0 || !CountPass())
            {
                return;
            }

            _running = true;
            _invalidatedWhileRunning = false;
            try
            {
                ((IView)_surface).Measure(frame.Width, frame.Height);
                ((IView)_surface).Arrange(frame);
            }
            finally
            {
                _running = false;
            }
        }

        /// <summary>False when this pass would be one too many in a burst: the passes stop until the content is quiet.</summary>
        private bool CountPass()
        {
            if (!_burst.IsRunning || _burst.Elapsed > BurstWindow)
            {
                _burst.Restart();
                _burstPasses = 0;
                _invalidations.Clear();
            }

            if (++_burstPasses <= BurstLimit)
            {
                return true;
            }

            _halted = true;
            _sinceHalt.Restart();
            _log.Info($"panel layout: \"{_name}\" asked for {_burstPasses} passes within {_burst.Elapsed.TotalMilliseconds:0} ms; stopped until it is quiet");
            var busiest = _invalidations.OrderByDescending(pair => pair.Value).Take(BusiestLogged).Select(pair => $"{pair.Key} ×{pair.Value}");
            _log.Info($"panel layout: invalidated most: {string.Join("; ", busiest)}");
            _surface.Dispatcher.DispatchDelayed(BurstWindow, ResumeWhenQuiet);
            return false;
        }

        /// <summary>After a stop: one pass once the content has been quiet for the window, else wait on.</summary>
        private void ResumeWhenQuiet()
        {
            if (!_halted)
            {
                return;
            }

            if (_sinceHalt.Elapsed < BurstWindow)
            {
                _surface.Dispatcher.DispatchDelayed(BurstWindow - _sinceHalt.Elapsed, ResumeWhenQuiet);
                return;
            }

            _halted = false;
            _passesInARow = 0;
            Queue();
        }
    }
}
