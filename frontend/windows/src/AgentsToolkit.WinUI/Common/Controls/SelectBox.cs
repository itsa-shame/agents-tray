using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A select drawn like an IDE's: a control-filled box with the chosen option's text and a chevron. A click lists the
///     options in a flyout (each row's AutomationId <c>select-option:&lt;value&gt;</c>, the chosen one ticked); picking one
///     runs <see cref="ChooseCommand" /> with the option's value, and the box shows <see cref="SelectedValue" /> (one way: the
///     view model decides). A search hit puts an accent ring around it (<see cref="IsMatch" />; its room is kept). The
///     options, the value and the command stay managed (see <see cref="CellButton" />); the test engine picks through
///     <see cref="Choose" />.
/// </summary>
public sealed partial class SelectBox : Button
{
    private const double RingWidth = 2;
    private const double BoxHeight = 32;

    private readonly Border _box = new()
    {
        Height = BoxHeight, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1),
        Padding = new Thickness(11, 0, 8, 0)
    };

    private readonly Border _ring = new()
        { CornerRadius = new CornerRadius(4 + RingWidth), BorderThickness = new Thickness(RingWidth) };

    private readonly TextBlock _text = new() { VerticalAlignment = VerticalAlignment.Center };
    private bool _hovered;
    private bool _isMatch;
    private bool _isOpen;
    private IReadOnlyList<SelectOption> _options = [];
    private string _placeholder = "";
    private object? _selectedValue;

    public SelectBox()
    {
        if (Application.Current.Resources.TryGetValue("TypeBody", out var body) && body is Style style)
            _text.Style = style;
        var layout = new Grid { ColumnSpacing = 8 };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var chevron = new Glyph { Icon = Icons.ChevronDown };
        Grid.SetColumn(chevron, 1);
        layout.Children.Add(_text);
        layout.Children.Add(chevron);
        _box.Child = layout;
        _ring.Child = _box;
        Content = _ring;
        PointerEntered += (_, _) => SetHover(true);
        PointerExited += (_, _) => SetHover(false);
        PointerCanceled += (_, _) => SetHover(false);
        Click += (_, _) => Open();
        Restyle();
    }

    /// <summary>The options, each a value and its text.</summary>
    public IReadOnlyList<SelectOption> Options
    {
        get => _options;
        set
        {
            _options = value ?? [];
            ShowSelected();
        }
    }

    /// <summary>The value of the option the box shows.</summary>
    public object? SelectedValue
    {
        get => _selectedValue;
        set
        {
            _selectedValue = value;
            ShowSelected();
        }
    }

    /// <summary>What picking an option runs, with the option's value.</summary>
    public ICommand? ChooseCommand { get; set; }

    /// <summary>How wide the list may be when wider than the box (0 = the box's width): long options keep their text.</summary>
    public double PopupWidth { get; set; }

    /// <summary>The text shown while no option is the selected one ("Add flag…"), in the secondary colour.</summary>
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? "";
            ShowSelected();
        }
    }

    public bool IsMatch
    {
        get => _isMatch;
        set
        {
            _isMatch = value;
            Restyle();
        }
    }

    /// <summary>
    ///     Picks the option with <paramref name="value" /> as a click on its row does: runs the command unless it is the
    ///     chosen one already. False when there is no such option or the command cannot run.
    /// </summary>
    public bool Choose(object? value)
    {
        var option = _options.FirstOrDefault(candidate => Equals(candidate.Value, value) ||
                                                          SelectOption.IdOf(candidate.Value) == SelectOption.IdOf(value ?? ""));
        if (option is null) return false;

        if (Equals(option.Value, _selectedValue)) return true;

        if (ChooseCommand?.CanExecute(option.Value) != true) return false;

        ChooseCommand.Execute(option.Value);
        return true;
    }

    private void Open()
    {
        if (!IsEnabled || _options.Count == 0) return;

        var flyout = new MenuFlyout { Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft };
        var presenter = new Style(typeof(MenuFlyoutPresenter));
        presenter.Setters.Add(new Setter(MinWidthProperty, Math.Max(ActualWidth, PopupWidth)));
        flyout.MenuFlyoutPresenterStyle = presenter;
        foreach (var option in _options)
        {
            var item = new ToggleMenuFlyoutItem { Text = option.Text, IsChecked = Equals(option.Value, _selectedValue) };
            AutomationProperties.SetAutomationId(item, SelectOption.IdOf(option.Value));
            var value = option.Value;
            item.Click += (_, _) => DispatcherQueue.TryEnqueue(() => Choose(value));
            flyout.Items.Add(item);
        }

        flyout.Opened += (_, _) => SetOpen(true);
        flyout.Closed += (_, _) => SetOpen(false);
        flyout.ShowAt(this);
    }

    private void ShowSelected()
    {
        var selected = _options.FirstOrDefault(option => Equals(option.Value, _selectedValue));
        _text.Text = selected?.Text ?? _placeholder;
        _text.Foreground = ThemeResources.Brush(selected is null && _placeholder.Length > 0
            ? "TextSecondaryBrush"
            : "TextPrimaryBrush");
        AutomationProperties.SetName(this, _text.Text);
    }

    private void SetHover(bool hovered)
    {
        _hovered = hovered;
        Restyle();
    }

    private void SetOpen(bool open)
    {
        _isOpen = open;
        Restyle();
    }

    private void Restyle()
    {
        _box.Background = ThemeResources.Brush(_hovered && !_isOpen ? "ControlFillHoverBrush" : "ControlFillBrush");
        _box.BorderBrush = ThemeResources.Brush(_isOpen ? "AccentFillBrush" : "ControlStrokeBrush");
        _ring.BorderBrush = ThemeResources.Brush(_isMatch ? "AccentFillBrush" : "ClearBrush");
    }
}
