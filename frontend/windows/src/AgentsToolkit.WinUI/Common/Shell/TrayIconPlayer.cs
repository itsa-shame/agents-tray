using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Dispatching;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     Shows the tray icon and plays its motion (<see cref="TrayAnimation" />): a timer runs only while the icon moves,
///     and a tick that changes nothing sends nothing to the taskbar. Lives on the UI thread.
/// </summary>
internal sealed class TrayIconPlayer
{
    private readonly IPlatformShell _shell;
    private readonly DispatcherQueueTimer _timer;
    private TrayIconState? _facts;
    private int _tick;
    private string _tooltip = "";

    public TrayIconPlayer(IPlatformShell shell, DispatcherQueue dispatcher)
    {
        _shell = shell;
        _timer = dispatcher.CreateTimer();
        _timer.Interval = TrayAnimation.Tick;
        _timer.Tick += (_, _) =>
        {
            _tick++;
            Draw(false);
        };
    }

    /// <summary>The icon on the taskbar now; null before the first one.</summary>
    public TrayIconState? Shown { get; private set; }

    /// <param name="facts">The counts and the panel's look; the face and the lamp are the player's.</param>
    /// <param name="motion">False: the desktop's animations are off.</param>
    /// <param name="force">Send the icon even if it is the one shown (the panel's look or size changed).</param>
    public void Show(TrayIconState facts, string tooltip, bool motion, bool force)
    {
        var moves = motion && TrayAnimation.Moves(facts);
        if (!force && facts == _facts && tooltip == _tooltip && moves == _timer.IsRunning) return;

        force |= tooltip != _tooltip;
        _facts = facts;
        _tooltip = tooltip;
        if (moves && !_timer.IsRunning)
        {
            _tick = 0;
            _timer.Start();
        }
        else if (!moves)
        {
            _timer.Stop();
        }

        Draw(force);
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private void Draw(bool force)
    {
        if (_facts is not { } facts) return;

        var state = _timer.IsRunning ? TrayAnimation.At(facts, _tick) : TrayAnimation.Still(facts);
        if (!force && state == Shown) return;

        _shell.UpdateTray(TrayIconRaster.Render(state), _tooltip);
        Shown = state;
    }
}
