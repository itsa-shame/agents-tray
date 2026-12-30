using AgentsToolkit.Core.Platform;
using AgentsToolkit.UI.Components.Card;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.UI.Common.Shell;

/// <summary>
///     The card's height: what its content wants, within the screen, plus a correction learnt from the
///     laid-out page. Window chrome eats pixels differently per state (MAUI's own title bar, AppWindow
///     counting a caption the card does not have), and the platform's size readback cannot be trusted;
///     the page's real height can. So after each resize the card compares the height it got with the
///     height it asked for and resizes once more by the difference.
/// </summary>
public sealed partial class TrayController
{
    private const double MinCardHeight = 160;
    private const double MaxHeightCorrection = 64;
    private static readonly TimeSpan HeightSettleDelay = TimeSpan.FromMilliseconds(150);
    private IDispatcherTimer? _heightCheck;

    private double _heightCorrection;
    private double _wantedSurfaceHeight;

    /// <summary>
    ///     A height error the card leaves alone. Catalyst lays a resized window out with a point of rounding either way, so a
    ///     tolerance of one point swung the correction between two values several times a second (KNOWN-ISSUES M11).
    /// </summary>
    private double HeightTolerance => _shell.Os == HostOs.MacOS ? 1.5 : 1;

    /// <summary>
    ///     The window size to ask for: the wanted card height plus the learnt correction, never taller than the screen
    ///     allows.
    /// </summary>
    private Size CardSize()
    {
        var max = Math.Max(MinCardHeight, _shell.MaxCardHeight(CardWindow!));
        var wanted = _viewModel.ShowSearchPanel || _viewModel.ShowSettingsPanel
            ? CardPage.SearchHeight
            : _page!.DesiredHeight();
        var window = Math.Min(Math.Clamp(wanted, MinCardHeight, max) + _heightCorrection, max);
        _wantedSurfaceHeight = window - _heightCorrection;
        return new Size(CardPage.CardWidth, window);
    }

    private void ResizeLater()
    {
        CardWindow?.Dispatcher.Dispatch(() =>
        {
            if (_cardVisible && CardWindow is not null) _shell.ResizeCard(CardWindow, CardSize());
        });
    }

    /// <summary>Layout passes come in bursts while a window resizes; the height is judged once they settle.</summary>
    private void CheckHeightLater()
    {
        if (CardWindow is null || _options.IsScreenshotRun) return;

        if (_heightCheck is null)
        {
            _heightCheck = CardWindow.Dispatcher.CreateTimer();
            _heightCheck.Interval = HeightSettleDelay;
            _heightCheck.IsRepeating = false;
            _heightCheck.Tick += (_, _) => CorrectHeight();
        }

        _heightCheck.Stop();
        _heightCheck.Start();
    }

    private void CorrectHeight()
    {
        if (!_cardVisible || _page is null || _wantedSurfaceHeight <= 0) return;

        var error = _wantedSurfaceHeight - _page.Surface.Height;
        if (Math.Abs(error) < HeightTolerance || Math.Abs(_heightCorrection + error) > MaxHeightCorrection) return;

        _heightCorrection += error;
        _logger.LogInformation("card: height off by {Off:0} after resizing, correction now {Correction:0}", error,
            _heightCorrection);
        ResizeLater();
    }
}