using System.Windows.Input;
using AgentsTray.UI.Design;
using Microsoft.Maui.Controls.Shapes;

namespace AgentsTray.UI.Controls;

/// <summary>An option of a <see cref="SelectBox" />: the value its command gets and the text it shows.</summary>
public sealed record SelectOption(object Value, string Text);

/// <summary>What shows a <see cref="SelectBox" />'s options: the view the box sits in (SettingsView).</summary>
public interface ISelectHost
{
    void ShowOptions(SelectBox box);
}

/// <summary>
///     A select (combo box) drawn by the app, like an IDE's: a control-filled box with the chosen option's text
///     and a chevron. A tap asks the nearest <see cref="ISelectHost" /> above it to list the options; picking one
///     runs <see cref="Command" /> with the option's value, and the box shows <see cref="SelectedValue" /> (one way,
///     like RadioRow). A search hit puts an accent ring around it (<see cref="IsMatch" />; the ring's room is kept
///     when hidden, so nothing shifts). Every colour is a resource (see CardButton).
/// </summary>
public sealed class SelectBox : ContentView
{
    /// <summary>The search ring's width around the box: the list lines up with the box inside it.</summary>
    public const double RingWidth = 2;

    private const double BoxHeight = 32;
    private const double CornerRadius = 4;
    private static readonly Thickness BoxPadding = new(11, 0, 8, 0);

    public static readonly BindableProperty OptionsProperty = BindableProperty.Create(
        nameof(Options), typeof(IReadOnlyList<SelectOption>), typeof(SelectBox), Array.Empty<SelectOption>(),
        propertyChanged: (b, _, _) => ((SelectBox)b).ShowSelected());

    public static readonly BindableProperty SelectedValueProperty = BindableProperty.Create(
        nameof(SelectedValue), typeof(object), typeof(SelectBox),
        propertyChanged: (b, _, _) => ((SelectBox)b).ShowSelected());

    public static readonly BindableProperty IsMatchProperty = BindableProperty.Create(
        nameof(IsMatch), typeof(bool), typeof(SelectBox), false,
        propertyChanged: (b, _, _) => ((SelectBox)b).Restyle());

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(SelectBox));

    /// <summary>How wide the list may be when wider than the box (0 = the box's width): long options keep their text.</summary>
    public static readonly BindableProperty PopupWidthProperty =
        BindableProperty.Create(nameof(PopupWidth), typeof(double), typeof(SelectBox), 0d);

    /// <summary>The text shown while no option is the selected one ("Add flag…"), in the secondary colour.</summary>
    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder), typeof(string), typeof(SelectBox), "",
        propertyChanged: (b, _, _) => ((SelectBox)b).ShowSelected());

    private readonly Border _box = new()
    {
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = CornerRadius },
        HeightRequest = BoxHeight,
        Padding = BoxPadding
    };

    private readonly Glyph _chevron = new() { Icon = Icons.ChevronDown };

    private readonly Border _ring = new()
    {
        StrokeThickness = RingWidth,
        StrokeShape = new RoundRectangle { CornerRadius = CornerRadius + RingWidth },
        Padding = new Thickness(0)
    };

    private readonly Label _text = new();
    private bool _hovered;
    private bool _isOpen;

    public SelectBox()
    {
        _text.SetDynamicResource(StyleProperty, "TypeBody");
        var layout = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        layout.Add(_text, 0);
        layout.Add(_chevron, 1);
        _box.Content = layout;
        _ring.Content = _box;
        Content = _ring;

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => SetHover(true);
        pointer.PointerExited += (_, _) => SetHover(false);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Open();
        _box.GestureRecognizers.Add(pointer);
        _box.GestureRecognizers.Add(tap);
        Restyle();
    }

    public IReadOnlyList<SelectOption> Options
    {
        get => (IReadOnlyList<SelectOption>)GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    public bool IsMatch
    {
        get => (bool)GetValue(IsMatchProperty);
        set => SetValue(IsMatchProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public double PopupWidth
    {
        get => (double)GetValue(PopupWidthProperty);
        set => SetValue(PopupWidthProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>The list is showing (set by the host): the box gets the accent stroke.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            _isOpen = value;
            Restyle();
        }
    }

    /// <summary>The option a list or sheet picked: runs the command unless it is already the chosen one.</summary>
    public void Choose(SelectOption option)
    {
        if (!Equals(option.Value, SelectedValue) && Command?.CanExecute(option.Value) == true)
            Command.Execute(option.Value);
    }

    private void Open()
    {
        if (!IsEnabled || Options.Count == 0) return;

        // The box only lives inside a host (SettingsView); without one there is nowhere to list the options.
        for (var parent = Parent; parent is not null; parent = parent.Parent)
            if (parent is ISelectHost host)
            {
                host.ShowOptions(this);
                return;
            }
    }

    private void ShowSelected()
    {
        var selected = Options.FirstOrDefault(option => Equals(option.Value, SelectedValue));
        _text.Text = selected?.Text ?? Placeholder;
        if (selected is null && Placeholder.Length > 0)
            _text.SetDynamicResource(Label.TextColorProperty, "TextSecondaryColor");
        else
            _text.SetDynamicResource(Label.TextColorProperty, "TextPrimaryColor");
    }

    private void SetHover(bool hovered)
    {
        _hovered = hovered;
        Restyle();
    }

    private void Restyle()
    {
        _box.SetDynamicResource(BackgroundProperty,
            _hovered && !_isOpen ? "ControlFillHoverBrush" : "ControlFillBrush");
        _box.SetDynamicResource(Border.StrokeProperty, _isOpen ? "AccentFillBrush" : "ControlStrokeBrush");
        _ring.SetDynamicResource(Border.StrokeProperty, IsMatch ? "AccentFillBrush" : "ClearBrush");
    }
}