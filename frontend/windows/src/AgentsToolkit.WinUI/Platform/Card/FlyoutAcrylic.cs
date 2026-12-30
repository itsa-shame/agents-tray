using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace AgentsToolkit.WinUI.Platform.Card;

/// <summary>
///     The card's acrylic, drawn as active whether or not the card has the focus, as the system's own flyouts are.
///     WinUI's DesktopAcrylicBackdrop follows the window's activation and drops the acrylic in an inactive window: a card
///     shown without the focus (by --show from another process, by the test engine) looked dimmed under its veil.
/// </summary>
internal sealed partial class FlyoutAcrylic(bool light) : SystemBackdrop
{
    private readonly SystemBackdropConfiguration _configuration = new()
    {
        IsInputActive = true,
        Theme = light ? SystemBackdropTheme.Light : SystemBackdropTheme.Dark
    };

    private DesktopAcrylicController? _controller;

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(target, xamlRoot);
        if (!DesktopAcrylicController.IsSupported()) return;

        _controller = new DesktopAcrylicController();
        _controller.AddSystemBackdropTarget(target);
        _controller.SetSystemBackdropConfiguration(_configuration);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop target)
    {
        base.OnTargetDisconnected(target);
        _controller?.RemoveSystemBackdropTarget(target);
        _controller?.Dispose();
        _controller = null;
    }
}
