using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A choice in the settings: a hover row (Theme.xaml's template) with a radio mark, or a check box
///     (<see cref="IsCheckBox" />), its text (marked when a search finds it) and an optional detail line under it (a
///     path). A click runs <see cref="Run" /> with <see cref="Parameter" />; both stay managed (see <see cref="CellButton" />).
/// </summary>
public sealed partial class RadioRow : Button
{
    private readonly CheckMark _check = new() { Visibility = Visibility.Collapsed };
    private readonly TextBlock _detail = new() { Visibility = Visibility.Collapsed };
    private readonly RadioMark _mark = new();
    private readonly MatchLabel _text = new();
    private bool _isCheckBox;
    private bool _isChecked;

    public RadioRow()
    {
        if (Application.Current.Resources.TryGetValue("TypeBody", out var body) && body is Style bodyStyle)
            _text.TextStyle = bodyStyle;
        if (Application.Current.Resources.TryGetValue("TypeCaption", out var caption) && caption is Style captionStyle)
            _detail.Style = captionStyle;

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(_text);
        texts.Children.Add(_detail);
        var layout = new Grid { ColumnSpacing = 12 };
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(_mark);
        layout.Children.Add(_check);
        Grid.SetColumn(texts, 1);
        layout.Children.Add(texts);
        Content = layout;
        Click += (_, _) =>
        {
            if (Run?.CanExecute(Parameter) == true) Run.Execute(Parameter);
        };
    }

    /// <summary>A check box instead of the radio mark: one of several independent choices.</summary>
    public bool IsCheckBox
    {
        get => _isCheckBox;
        set
        {
            _isCheckBox = value;
            _mark.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            _check.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public string Text
    {
        get => _text.Text;
        set
        {
            _text.Text = value;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this, value ?? "");
        }
    }

    public string Detail
    {
        get => _detail.Text;
        set
        {
            _detail.Text = value ?? "";
            _detail.Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            _isChecked = value;
            _mark.IsChecked = value;
            _check.IsChecked = value;
        }
    }

    public bool IsMatch
    {
        get => _text.IsMatch;
        set => _text.IsMatch = value;
    }

    /// <summary>What a click runs.</summary>
    public ICommand? Run { get; set; }

    /// <summary>The value <see cref="Run" /> gets.</summary>
    public object? Parameter { get; set; }
}
