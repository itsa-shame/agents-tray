using AgentsTray.Domain.Config;
using AgentsTray.WinUI.Design;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace AgentsTray.WinUI.Common.Controls;

/// <summary>
///     The functions the XAML binds through (<c>{x:Bind controls:Ui.…}</c>) where the MAUI client used triggers: a value
///     picked from view-model state, compiled, without reflection.
/// </summary>
public static class Ui
{
    private const double Dimmed = 0.35;

    /// <summary>A view model's list as an ItemsSource a NativeAOT build can hand to WinUI (<see cref="BindableItems" />).</summary>
    public static BindableItems Items(System.Collections.IEnumerable? items)
    {
        return items is null ? BindableItems.Empty : new BindableItems(items);
    }

    public static Visibility Collapsed(bool value)
    {
        return value ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Shown but unseen when false: the element keeps its room, so nothing shifts.</summary>
    public static double Seen(bool value)
    {
        return value ? 1 : 0;
    }

    /// <summary>A pager arrow that cannot turn further.</summary>
    public static double Dim(bool enabled)
    {
        return enabled ? 1 : Dimmed;
    }

    public static FontWeight Strong(bool value)
    {
        return value ? FontWeights.SemiBold : FontWeights.Normal;
    }

    /// <summary><paramref name="downward" /> picks the far row of a card opened downward from a tray at the top.</summary>
    public static int Row(bool downward, int upward, int downwardRow)
    {
        return downward ? downwardRow : upward;
    }

    /// <summary>A running session's dot: accent while working, caution while it waits for an answer, else tertiary.</summary>
    public static Brush SessionDot(bool working, bool waiting)
    {
        return ThemeResources.Brush(working ? "AccentFillBrush" : waiting ? "CautionBrush" : "TextTertiaryBrush");
    }

    /// <summary>A limit's percentage: primary text, caution from 80 %, critical from 95 %.</summary>
    public static Brush Level(bool caution, bool critical)
    {
        return ThemeResources.Brush(critical ? "CriticalBrush" : caution ? "CautionBrush" : "TextPrimaryBrush");
    }

    /// <summary>A session's context: primary text, critical when it is nearly full.</summary>
    public static Brush Warn(bool warn)
    {
        return ThemeResources.Brush(warn ? "CriticalBrush" : "TextPrimaryBrush");
    }

    public static Brush MeterFill(bool warn)
    {
        return ThemeResources.Brush(warn ? "CriticalBrush" : "AccentFillBrush");
    }

    public static Brush PageDot(bool current)
    {
        return ThemeResources.Brush(current ? "AccentFillBrush" : "TrackFillBrush");
    }

    public static Brush Selection(bool selected)
    {
        return ThemeResources.Brush(selected ? "SelectionFillBrush" : "ClearBrush");
    }

    public static Brush Tint(TileColor color)
    {
        return ThemeResources.Brush(ThemeResources.TileTintKey(color));
    }

    public static double TileSize(bool icon)
    {
        return icon ? 37 : 76;
    }

    public static Thickness TilePadding(bool icon)
    {
        return icon ? new Thickness(2, 2, 2, 1) : new Thickness(4, 3, 4, 2);
    }

    public static double RingBox(bool icon)
    {
        return icon ? 30 : 48;
    }

    public static double TileContentSpacing(bool icon)
    {
        return icon ? 1 : 2;
    }

    /// <summary>The gap after a tile: 4 × 76 + 3 × 14 tiles, 8 × 37 + 7 × 7 icons across the 348.</summary>
    public static Thickness TileMargin(bool icon)
    {
        return new Thickness(0, 0, icon ? 7 : 14, 0);
    }

    /// <summary>The history's page number: the current one in the accent.</summary>
    public static ButtonKind PageKind(bool current)
    {
        return current ? ButtonKind.Accent : ButtonKind.Text;
    }

    // AutomationIds of the rows (docs/testing/harness/ui-ids.md).
    public static string HistoryTabId(string? folder)
    {
        return "history-tab:" + (folder ?? "all");
    }

    public static string SessionId(string id)
    {
        return "session:" + id;
    }

    public static string RecentId(string id)
    {
        return "recent:" + id;
    }

    public static string TileId(string id)
    {
        return "tile:" + id;
    }

    public static string DetailsId(string id)
    {
        return "details:" + id;
    }
}
