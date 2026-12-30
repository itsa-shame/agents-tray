using AgentsToolkit.UI.Common.Controls;
using AgentsToolkit.UI.Common.Platform;
using AgentsToolkit.UI.Design;

namespace AgentsToolkit.UI.Components.Menus;

/// <summary>
///     The rows of a <see cref="MenuLayer" />'s list, built from <see cref="MenuEntry" /> data like a WinUI menu: a
///     command
///     (the default entry in strong text, a disabled one greyed out and inert, a check mark where set), a separator, a
///     submenu (a chevron on the right), and over a submenu's entries a row that goes back. A list with check marks or a
///     way back gives every row the mark column, and one with submenus the chevron column, so its texts line up.
/// </summary>
internal static class MenuRows
{
    public const double RowHeight = 32;
    public const double SeparatorHeight = 9;
    public const double MinListWidth = 160;

    private const double MarkColumn = 16;
    private const double ColumnGap = 8;
    private const double FallbackCharWidth = 7.5;
    private static readonly Thickness RowPadding = new(8, 0);

    /// <param name="title">The submenu's title over its entries (a row that goes back); null for the menu itself.</param>
    public static Built Build(string? title, IReadOnlyList<MenuEntry> entries, Action<MenuCommand> choose,
        Action<SubMenu> open, Action back)
    {
        var columns = new Columns(
            title is not null || entries.OfType<MenuCommand>().Any(command => command.IsChecked),
            entries.Any(entry => entry is SubMenu));
        var rows = new List<View>();
        var texts = new List<Label>();
        if (title is not null)
        {
            var header = Text(title, true, true);
            texts.Add(header);
            rows.Add(Row(columns, header, Mark(Icons.ChevronLeft), null, back));
            rows.Add(Separator());
        }

        foreach (var entry in entries)
            switch (entry)
            {
                case MenuCommand command:
                    var label = Text(command.Text, command.IsDefault, command.IsEnabled);
                    texts.Add(label);
                    var row = Row(columns, label, command.IsChecked ? Mark(Icons.Check) : null, null,
                        command.IsEnabled ? () => choose(command) : null);
                    if (command.Id is { } id) row.AutomationId = IdOf(id);
                    rows.Add(row);
                    break;
                case SubMenu sub:
                    var subText = Text(sub.Text, false, true);
                    texts.Add(subText);
                    rows.Add(Row(columns, subText, null, Mark(Icons.ChevronRight), () => open(sub)));
                    break;
                case MenuSeparator:
                    rows.Add(Separator());
                    break;
            }

        var fixedWidth = RowPadding.HorizontalThickness + (columns.Marks ? MarkColumn + ColumnGap : 0) +
                         (columns.Chevrons ? ColumnGap + MarkColumn : 0);
        return new Built(rows, rows.Sum(row => row.HeightRequest), texts, fixedWidth);
    }

    /// <summary>
    ///     The width the list asks for: its widest text as the platform measures it (an estimate where a label has no
    ///     handler yet), plus the columns beside the texts, at least <see cref="MinListWidth" />.
    /// </summary>
    public static double Width(Built built)
    {
        var widest = 0.0;
        foreach (var text in built.Texts)
        {
            var measured = text.Handler is null ? 0 : ((IView)text).Measure(double.PositiveInfinity, RowHeight).Width;
            widest = Math.Max(widest, measured > 0 ? measured : (text.Text?.Length ?? 0) * FallbackCharWidth);
        }

        return Math.Max(MinListWidth, Math.Ceiling(widest) + built.FixedWidth);
    }

    /// <summary>The AutomationId of a command's row: <c>menu-item:</c> and the command's <see cref="MenuCommand.Id" />.</summary>
    public static string IdOf(string id)
    {
        return "menu-item:" + id;
    }

    private static Label Text(string text, bool strong, bool enabled)
    {
        var label = new Label { Text = text, VerticalOptions = LayoutOptions.Center };
        label.SetDynamicResource(VisualElement.StyleProperty, strong ? "TypeBodyStrong" : "TypeBody");
        label.LineBreakMode = LineBreakMode.MiddleTruncation;
        if (!enabled) label.SetDynamicResource(Label.TextColorProperty, "TextDisabledColor");

        return label;
    }

    private static Glyph Mark(string icon)
    {
        var glyph = new Glyph { Icon = icon };
        glyph.SetDynamicResource(Glyph.StrokeProperty, "TextPrimaryBrush");
        return glyph;
    }

    /// <summary>
    ///     A row: [mark] text [chevron]; the hover fill and a tap when <paramref name="tapped" /> is set; its whole text
    ///     as a tip.
    /// </summary>
    private static Border Row(Columns columns, Label text, View? mark, View? chevron, Action? tapped)
    {
        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(columns.Marks ? MarkColumn + ColumnGap : 0)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(columns.Chevrons ? ColumnGap + MarkColumn : 0))
            }
        };
        if (mark is not null)
        {
            mark.HorizontalOptions = LayoutOptions.Start;
            grid.Add(mark, 0);
        }

        grid.Add(text, 1);
        if (chevron is not null)
        {
            chevron.HorizontalOptions = LayoutOptions.End;
            grid.Add(chevron, 2);
        }

        var row = new Border { Content = grid, HeightRequest = RowHeight, Padding = RowPadding };
        ToolTipProperties.SetText(row, text.Text);
        if (tapped is null)
        {
            row.SetDynamicResource(VisualElement.StyleProperty, "Row");
            return row;
        }

        row.SetDynamicResource(VisualElement.StyleProperty, "HoverRow");
        row.Behaviors.Add(new HoverBehavior());
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => tapped();
        row.GestureRecognizers.Add(tap);
        return row;
    }

    /// <summary>A hairline across the list with room above and below, <see cref="SeparatorHeight" /> tall.</summary>
    private static Grid Separator()
    {
        var line = new BoxView { HeightRequest = 1, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
        line.SetDynamicResource(BoxView.ColorProperty, "DividerColor");
        return new Grid { HeightRequest = SeparatorHeight, InputTransparent = true, Children = { line } };
    }

    /// <summary>A built list: its rows, their total height, the labels to measure and the width beside the texts.</summary>
    public sealed record Built(IReadOnlyList<View> Rows, double Height, IReadOnlyList<Label> Texts, double FixedWidth);

    private sealed record Columns(bool Marks, bool Chevrons);
}