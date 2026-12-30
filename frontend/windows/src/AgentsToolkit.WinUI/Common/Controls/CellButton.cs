using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A clickable cell whose command takes a value of any type (a tile colour, a view): a Button (keyboard, automation
///     Invoke, which the test engine uses) that keeps its command and parameter in plain properties, so neither crosses
///     into WinRT. A boxed .NET enum given to a WinRT property cannot be marshalled under NativeAOT. Theme.xaml draws it
///     as a bare box; the row around it gives the hover fill.
/// </summary>
public sealed partial class CellButton : Button
{
    public CellButton()
    {
        Click += (_, _) =>
        {
            if (Run?.CanExecute(Parameter) == true) Run.Execute(Parameter);
        };
    }

    /// <summary>What a click runs.</summary>
    public ICommand? Run { get; set; }

    /// <summary>The value <see cref="Run" /> gets.</summary>
    public object? Parameter { get; set; }
}
