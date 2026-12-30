namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     A label a search can mark: the accent area behind its text while <see cref="IsMatch" /> is set. It
///     hugs its text (start-aligned), so the mark covers only the words. Colours come from resources only.
/// </summary>
public sealed class MatchLabel : Label
{
    public static readonly BindableProperty IsMatchProperty = BindableProperty.Create(
        nameof(IsMatch), typeof(bool), typeof(MatchLabel), false,
        propertyChanged: (b, _, _) => ((MatchLabel)b).Restyle());

    public MatchLabel()
    {
        HorizontalOptions = LayoutOptions.Start;
        Restyle();
    }

    public bool IsMatch
    {
        get => (bool)GetValue(IsMatchProperty);
        set => SetValue(IsMatchProperty, value);
    }

    private void Restyle()
    {
        SetDynamicResource(BackgroundColorProperty, IsMatch ? "AccentAreaColor" : "ClearColor");
    }
}