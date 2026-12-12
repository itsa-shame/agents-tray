using System.ComponentModel;
using AgentsTray.WinUI.Components.Machines.ViewModels;
using AgentsTray.WinUI.Resources;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Machines;

public sealed partial class RunStepsView : UserControl
{
    private RunViewModel _viewModel = new(Texts.For(Domain.Config.Language.En));

    public RunStepsView()
    {
        InitializeComponent();
    }

    /// <summary>The run this list shows; set by the view that holds it (and again when its run object changes).</summary>
    public RunViewModel ViewModel
    {
        get => _viewModel;
        set
        {
            if (ReferenceEquals(_viewModel, value)) return;

            _viewModel.PropertyChanged -= OnChanged;
            _viewModel = value;
            _viewModel.PropertyChanged += OnChanged;
            Bindings.Update();
        }
    }

    /// <summary>New output keeps its last line in sight, as a terminal does.</summary>
    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RunViewModel.Output)) return;

        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low,
            () => OutputScroll.ChangeView(null, OutputScroll.ScrollableHeight, null, true));
    }
}
