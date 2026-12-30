using AgentsToolkit.WinUI.Components.Settings.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Mcp;

public sealed partial class McpPage : UserControl
{
    /// <summary>The settings' view model; set once by the settings view.</summary>
    public SettingsViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The MCP server page has no view model yet.");
        set
        {
            _viewModel = value;
            Bindings.Update();
        }
    }

    private SettingsViewModel? _viewModel;

    public McpPage()
    {
        InitializeComponent();
    }
}
