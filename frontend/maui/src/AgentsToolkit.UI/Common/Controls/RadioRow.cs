using System.Windows.Input;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     A choice in the settings: a hover row with a radio mark (or a check box, <see cref="IsCheckBox" />), its
///     text (marked when a search finds it) and an optional detail line under it (a path, middle-truncated).
///     A tap runs <see cref="Command" />.
/// </summary>
public sealed class RadioRow : ContentView
{
    public static readonly BindableProperty IsCheckBoxProperty = BindableProperty.Create(
        nameof(IsCheckBox), typeof(bool), typeof(RadioRow), false,
        propertyChanged: (b, _, value) => ((RadioRow)b).ShowMark((bool)value));

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(RadioRow), "",
        propertyChanged: (b, _, value) => ((RadioRow)b)._text.Text = (string)value);

    public static readonly BindableProperty DetailProperty = BindableProperty.Create(
        nameof(Detail), typeof(string), typeof(RadioRow), "",
        propertyChanged: (b, _, value) => ((RadioRow)b).ShowDetail((string)value));

    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(RadioRow), false, propertyChanged: (b, _, value) =>
        {
            var row = (RadioRow)b;
            row._mark.IsChecked = (bool)value;
            row._check.IsChecked = (bool)value;
        });

    public static readonly BindableProperty IsMatchProperty = BindableProperty.Create(
        nameof(IsMatch), typeof(bool), typeof(RadioRow), false,
        propertyChanged: (b, _, value) => ((RadioRow)b)._text.IsMatch = (bool)value);

    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(RadioRow));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(RadioRow));

    private readonly CheckMark _check = new() { IsVisible = false };
    private readonly Label _detail = new() { LineBreakMode = LineBreakMode.MiddleTruncation, IsVisible = false };

    private readonly RadioMark _mark = new();
    private readonly MatchLabel _text = new();

    public RadioRow()
    {
        _text.SetDynamicResource(StyleProperty, "TypeBody");
        _detail.SetDynamicResource(StyleProperty, "TypeCaption");
        var texts = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _text, _detail } };
        var layout = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        layout.Add(_mark, 0);
        layout.Add(_check, 0);
        layout.Add(texts, 1);

        var row = new Border { Content = layout };
        row.SetDynamicResource(StyleProperty, "HoverRow");
        row.Behaviors.Add(new HoverBehavior());
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
        };
        row.GestureRecognizers.Add(tap);
        Content = row;
    }

    /// <summary>A check box instead of the radio mark: one of several independent choices.</summary>
    public bool IsCheckBox
    {
        get => (bool)GetValue(IsCheckBoxProperty);
        set => SetValue(IsCheckBoxProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Detail
    {
        get => (string)GetValue(DetailProperty);
        set => SetValue(DetailProperty, value);
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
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

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    private void ShowMark(bool checkBox)
    {
        _mark.IsVisible = !checkBox;
        _check.IsVisible = checkBox;
    }

    private void ShowDetail(string detail)
    {
        _detail.Text = detail;
        _detail.IsVisible = detail.Length > 0;
    }
}