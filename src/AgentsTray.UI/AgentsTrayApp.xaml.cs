using AgentsTray.UI.Design;
using AgentsTray.UI.Shell;

namespace AgentsTray.UI;

/// <summary>Tray app for Claude agents: subscriptions with limits, active and recent sessions.</summary>
public partial class AgentsTrayApp : Application
{
    private readonly TrayController _controller;

    public AgentsTrayApp(TrayController controller)
    {
        InitializeComponent();
        _controller = controller;
        ThemeResources.ApplyFonts(Resources, controller.Os);
        ThemeResources.Apply(Resources, controller.Colors);
    }

    protected override Window CreateWindow(IActivationState? activationState) => _controller.CreateWindow();
}
