using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Platform.Shell;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A launch method's icon: the app's own (<see cref="AppIcons" />), its kind's glyph until it is read or when it has
///     none. <see cref="App" /> is a <see cref="LaunchApp" />, or null for nothing.
/// </summary>
public sealed partial class AppIcon : Grid
{
    public static readonly DependencyProperty AppProperty = DependencyProperty.Register(
        nameof(App), typeof(object), typeof(AppIcon),
        new PropertyMetadata(null, (d, _) => ((AppIcon)d).Show()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(AppIcon),
        new PropertyMetadata(16d, (d, _) => ((AppIcon)d).Resize()));

    private readonly Glyph _glyph = new();
    private readonly Image _image = new() { Stretch = Microsoft.UI.Xaml.Media.Stretch.Uniform };

    public AppIcon()
    {
        IsHitTestVisible = false;
        Children.Add(_glyph);
        Children.Add(_image);
        Resize();
    }

    public object? App
    {
        get => GetValue(AppProperty);
        set => SetValue(AppProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    private void Resize()
    {
        Width = Height = _image.Width = _image.Height = Size;
        _glyph.Size = Size;
    }

    private async void Show()
    {
        _image.Source = null;
        if (App is not LaunchApp app)
        {
            _glyph.Icon = "";
            return;
        }

        _glyph.Icon = Icons.ForLaunchApp(app.Kind);
        _glyph.Visibility = Visibility.Visible;
        var source = await AppIcons.For(app);
        if (!ReferenceEquals(App, app) || source is null) return;

        _image.Source = source;
        _glyph.Visibility = Visibility.Collapsed;
    }
}
