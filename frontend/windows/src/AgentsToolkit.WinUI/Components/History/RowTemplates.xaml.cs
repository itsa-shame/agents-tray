using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Components.History;

/// <summary>The rows the card and the history window share (x:Bind templates need a class of their own).</summary>
public sealed partial class RowTemplates : ResourceDictionary
{
    public RowTemplates()
    {
        InitializeComponent();
    }
}
