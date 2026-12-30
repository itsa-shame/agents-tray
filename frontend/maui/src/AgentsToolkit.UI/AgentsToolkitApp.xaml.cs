using AgentsToolkit.UI.Common.Shell;
using AgentsToolkit.UI.Design;

namespace AgentsToolkit.UI;

/// <summary>Tray app for Claude agents: subscriptions with limits, active and recent sessions.</summary>
public partial class AgentsToolkitApp : Application
{
    private readonly TrayController _controller;

    public AgentsToolkitApp(TrayController controller)
    {
        InitializeComponent();
        _controller = controller;
        ThemeResources.ApplyFonts(Resources, controller.Os);
        ThemeResources.Apply(Resources, controller.Colors);
    }

    /// <summary>
    ///     The card, once. Windows the app opens itself (the settings and history windows) come through OpenWindow, not here;
    ///     a scene the
    ///     system opens on its own after that (Mac Catalyst restoring a window from the last run) gets an empty window that
    ///     closes again at once, so the card is never made twice.
    /// </summary>
    protected override Window CreateWindow(IActivationState? activationState)
    {
        if (_controller.CardWindow is null) return _controller.CreateWindow();

        var stray = new Window(new ContentPage());
        stray.Created += (_, _) => stray.Dispatcher.Dispatch(() => _controller.CloseWindow(stray));
        return stray;
    }
}