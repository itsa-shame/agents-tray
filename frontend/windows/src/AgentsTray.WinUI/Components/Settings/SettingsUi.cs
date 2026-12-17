using AgentsTray.Domain.Config;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace AgentsTray.WinUI.Components.Settings;

/// <summary>
///     The settings view's x:Bind functions (where the MAUI view used triggers and StringFormat): colours by state, the
///     tree's chevron and indent, and the rows' AutomationIds (docs/testing/harness/ui-ids.md).
/// </summary>
public static class SettingsUi
{
    private const double TreeIndentStep = 16;

    /// <summary>
    ///     An enum's name as the parameter of a <c>RelayCommand&lt;TEnum&gt;</c> (which reads it back): a boxed .NET enum
    ///     cannot be handed to a WinRT property under NativeAOT, a string can.
    /// </summary>
    public static string EnumName(Enum value)
    {
        return value.ToString();
    }

    /// <summary>A tree section's chevron: down while open, right while closed.</summary>
    public static string Chevron(bool expanded)
    {
        return expanded ? Icons.ChevronDown : Icons.ChevronRight;
    }

    /// <summary>Each tree level indents 16.</summary>
    public static Thickness TreeIndent(int depth)
    {
        return new Thickness(depth * TreeIndentStep, 0, 0, 0);
    }

    /// <summary>Secondary text where <paramref name="secondary" />, else primary ("without configuration").</summary>
    public static Brush Secondary(bool secondary)
    {
        return ThemeResources.Brush(secondary ? "TextSecondaryBrush" : "TextPrimaryBrush");
    }

    /// <summary>Tertiary text unless <paramref name="shown" /> (a hidden history folder).</summary>
    public static Brush TertiaryUnless(bool shown)
    {
        return ThemeResources.Brush(shown ? "TextPrimaryBrush" : "TextTertiaryBrush");
    }

    /// <summary>A dangerous flag in the caution colour.</summary>
    public static Brush CautionIf(bool caution)
    {
        return ThemeResources.Brush(caution ? "CautionBrush" : "TextPrimaryBrush");
    }

    /// <summary>The feed's state: critical on an error, else the caption's secondary colour.</summary>
    public static Brush FeedText(bool error)
    {
        return ThemeResources.Brush(error ? "CriticalBrush" : "TextSecondaryBrush");
    }

    /// <summary>A colour swatch's ring: the accent around the tile's current colour.</summary>
    public static Brush AccentRing(bool isChecked)
    {
        return ThemeResources.Brush(isChecked ? "AccentFillBrush" : "ClearBrush");
    }

    /// <summary>A shortcut's key cap: the accent while it records.</summary>
    public static Brush KeyCapStroke(bool recording)
    {
        return ThemeResources.Brush(recording ? "AccentFillBrush" : "DividerBrush");
    }

    /// <summary>"Find by shortcut" is on while it waits for keys.</summary>
    public static ButtonKind FindKind(bool finding)
    {
        return finding ? ButtonKind.IconAccent : ButtonKind.Icon;
    }

    public static string NavId(SettingsPageId page)
    {
        return "settings-nav:" + page;
    }

    public static string TilesViewId(TileMode? mode)
    {
        return "tiles-view:" + (mode?.ToString() ?? "auto");
    }

    public static string SubscriptionId(string id)
    {
        return "subscription:" + id;
    }

    public static string InstallId(string executable)
    {
        return "install:" + executable;
    }

    public static string ConfigId(string key)
    {
        return "config:" + key;
    }

    public static string SubscriptionConfigId(string id)
    {
        return "subscription-config:" + id;
    }

    /// <summary>A row of the Method page's table: by its app's code (<c>method:default</c> for "Default (…)").</summary>
    public static string MethodId(string id)
    {
        return "method:" + id;
    }

    public static string EnvId(string name)
    {
        return "env:" + name;
    }

    public static string HistoryFolderId(string folder)
    {
        return "history-folder:" + folder;
    }

    /// <summary>A row of Settings › Launch › Folders (docs/testing/harness/ui-ids.md).</summary>
    public static string LaunchFolderId(string folder)
    {
        return "launch-folder:" + folder;
    }

    /// <summary>A telemetry switch's row on the configurations page.</summary>
    public static string TelemetryId(string id)
    {
        return "telemetry:" + id;
    }

    /// <summary>A cell the row cannot change (the default folder's "shown") is drawn faint.</summary>
    public static double LockedOpacity(bool canChange)
    {
        return canChange ? 1 : 0.4;
    }

    public static string ShortcutId(HotkeyAction? action)
    {
        return "shortcut:" + action;
    }

    public static string SeedId(string key)
    {
        return "seed:" + key;
    }

    /// <summary>A check box of a new subscription's sources, by the source subscription's id.</summary>
    public static string SourceId(string id)
    {
        return "source:" + id;
    }

    /// <summary>A kind's check box in the copy to another agent: <c>transfer-kind:skills</c>.</summary>
    public static string TransferKindId(TransferKind kind)
    {
        return "transfer-kind:" + kind.ToString().ToLowerInvariant();
    }

    /// <summary>A shortcut row's action as its command's parameter (a group row has none).</summary>
    public static string ActionName(HotkeyAction? action)
    {
        return action?.ToString() ?? "";
    }
}
