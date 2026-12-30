using System.ComponentModel;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Resources;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;

namespace AgentsToolkit.WinUI.Components.Machines;

public sealed partial class RunStepsView : UserControl
{
    /// <summary>How long a copy button shows its tick (or its warning when the clipboard was busy).</summary>
    private static readonly TimeSpan CopiedMarkTime = TimeSpan.FromSeconds(1.5);

    /// <summary>The box's height when OutputBox's style has not set one (Theme.xaml's OutputHeight).</summary>
    private const double DefaultOutputHeight = 160;

    private readonly OutputColorizer _colorizer = new();
    private RunViewModel _viewModel = new(Texts.For(Domain.Config.Language.En));
    private double _minOutputHeight;
    private ScrollViewer? _page;
    private FrameworkElement? _pageContent;
    private string _shownOutput = "";

    public RunStepsView()
    {
        InitializeComponent();
        _minOutputHeight = double.IsNaN(OutputBox.Height) ? DefaultOutputHeight : OutputBox.Height;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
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
            ShowOutput();
        }
    }

    /// <summary>
    ///     The output box takes the free height of the page that scrolls around this view (a window's page), so it grows
    ///     with the window; never lower than its fixed height. Off: the fixed height (a run inside the settings).
    /// </summary>
    public bool FillsHeight { get; set; }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RunViewModel.Output)) return;

        ShowOutput();
        // New output keeps its last line in sight, as a terminal does.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low,
            () => OutputScroll.ChangeView(null, OutputScroll.ScrollableHeight, null, true));
    }

    /// <summary>
    ///     The output's lines coloured. Output that grew at its end gets only its new lines; other output (another step's,
    ///     or the oldest lines dropped past RunStep.MaxLines) is drawn again.
    /// </summary>
    private void ShowOutput()
    {
        var output = _viewModel.Output;
        var inlines = OutputText.Inlines;
        string added;
        if (_shownOutput.Length > 0 && output.Length > _shownOutput.Length && output.StartsWith(_shownOutput, StringComparison.Ordinal)
            && output[_shownOutput.Length] == '\n')
        {
            added = output[(_shownOutput.Length + 1)..];
            inlines.Add(new LineBreak());
        }
        else
        {
            inlines.Clear();
            _colorizer.Reset();
            added = output;
        }

        _shownOutput = output;
        if (added.Length == 0) return;

        var lines = added.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) inlines.Add(new LineBreak());
            foreach (var span in _colorizer.Next(lines[i])) inlines.Add(RunOf(span));
        }
    }

    private static Run RunOf(OutputSpan span)
    {
        var run = new Run { Text = span.Text };
        var brush = BrushOf(span.Kind);
        if (brush is not null) run.Foreground = brush;
        return run;
    }

    /// <summary>Null: the output's own colour (OutputText).</summary>
    private static Brush? BrushOf(OutputKind kind)
    {
        return kind switch
        {
            OutputKind.Quiet => ThemeResources.Brush("TextTertiaryBrush"),
            OutputKind.Error => ThemeResources.Brush("CriticalBrush"),
            OutputKind.Warning => ThemeResources.Brush("CautionBrush"),
            OutputKind.Success => ThemeResources.Brush("SuccessBrush"),
            OutputKind.Link => ThemeResources.Brush("AccentTextBrush"),
            _ => null
        };
    }

    private void OnCopyOutput(object sender, RoutedEventArgs e)
    {
        Copy(CopyOutputButton, _viewModel.Output);
    }

    private void OnCopyError(object sender, RoutedEventArgs e)
    {
        Copy(CopyErrorButton, _viewModel.FailureDetail);
    }

    /// <summary>The text on the clipboard; the button shows a tick for a moment (a warning when Windows refused).</summary>
    private void Copy(CardButton button, string text)
    {
        button.Icon = ClipboardText.TrySet(text) ? Icons.Check : Icons.Warning;
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = CopiedMarkTime;
        timer.IsRepeating = false;
        timer.Tick += (_, _) => button.Icon = Icons.Copy;
        timer.Start();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!FillsHeight) return;

        _page = PageAround();
        _pageContent = _page?.Content as FrameworkElement;
        if (_page is null) return;

        // The page's view (the window resized), the page's content, and this view itself: the content keeps the view's
        // height while it is shorter, so a part of this view that goes (the failure) shows only here.
        _page.SizeChanged += OnPageSizeChanged;
        if (_pageContent is not null) _pageContent.SizeChanged += OnPageSizeChanged;
        SizeChanged += OnPageSizeChanged;
        FitSoon();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_page is not null) _page.SizeChanged -= OnPageSizeChanged;
        if (_pageContent is not null) _pageContent.SizeChanged -= OnPageSizeChanged;
        SizeChanged -= OnPageSizeChanged;
        _page = null;
        _pageContent = null;
    }

    private void OnPageSizeChanged(object sender, SizeChangedEventArgs e)
    {
        FitSoon();
    }

    /// <summary>After the layout pass: the page's extent is known only then.</summary>
    private void FitSoon()
    {
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Fit);
    }

    /// <summary>
    ///     The box as high as the page leaves free: the page's view minus everything else on it, the content's own height
    ///     (its desired size: a content shorter than the view is stretched to it, so its extent and its actual height
    ///     tell nothing) without the box. The same height again changes nothing, so the size events it causes end there.
    /// </summary>
    private void Fit()
    {
        if (_page is null || OutputBox.Visibility != Visibility.Visible || OutputBox.ActualHeight <= 0) return;

        var content = _pageContent?.DesiredSize.Height ?? _page.ExtentHeight;
        var others = content - OutputBox.ActualHeight;
        var height = Math.Max(_minOutputHeight, Math.Floor(_page.ViewportHeight - others));
        if (Math.Abs(height - OutputBox.Height) >= 1) OutputBox.Height = height;
    }

    private ScrollViewer? PageAround()
    {
        for (var parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ScrollViewer page) return page;
        }

        return null;
    }
}
