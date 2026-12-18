using AgentsTray.WinUI.Common.Sheets;
using AgentsTray.WinUI.Components.Folders;
using AgentsTray.WinUI.Components.Folders.ViewModels;
using AgentsTray.WinUI.Components.Machines;
using AgentsTray.WinUI.Components.Machines.ViewModels;
using AgentsTray.WinUI.Components.Memory;
using AgentsTray.WinUI.Components.Memory.ViewModels;
using AgentsTray.WinUI.Components.Toolkit;
using AgentsTray.WinUI.Components.Toolkit.ViewModels;
using AgentsTray.WinUI.Components.Settings.Sheets;
using AgentsTray.WinUI.Components.Settings.ViewModels;
using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml;

namespace AgentsTray.WinUI.Components.Settings;

/// <summary>The page of each sheet the settings open (docs/settings-sheets/PLAN.md), by its view model's kind.</summary>
public static class SettingsSheets
{
    /// <summary>The sheet's own view, which the frame puts between its path and its buttons.</summary>
    public static UIElement Body(SheetViewModel sheet, SettingsViewModel settings)
    {
        return sheet switch
        {
            MemoryImportSheetViewModel import => new MemoryImportSheet(import),
            ToolkitMergeSheetViewModel toolkit => new ToolkitMergeSheet(toolkit),
            ToolkitHistorySheetViewModel history => new ToolkitHistorySheet(history),
            ToolkitClearSheetViewModel clear => new ToolkitClearSheet(clear),
            SyncSheetViewModel sync => new SyncSheet(sync),
            SubscriptionSheetViewModel subscription => new SubscriptionSheet(subscription, settings),
            ConfigurationSheetViewModel configuration => new ConfigurationSheet(configuration, settings),
            VersionsSheetViewModel versions => new VersionsSheet(versions, settings),
            UpdateSheetViewModel update => new UpdateSheet(update),
            PatternsSheetViewModel patterns => new PatternsSheet(patterns),
            _ => throw new ArgumentOutOfRangeException(nameof(sheet), sheet.GetType().Name, "A sheet without a view.")
        };
    }
}
