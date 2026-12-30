using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Folders;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Components.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Mcp;
using AgentsToolkit.WinUI.Components.Mcp.ViewModels;
using AgentsToolkit.WinUI.Components.Memory;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Components.Toolkit;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Sheets;
using AgentsToolkit.WinUI.Components.Settings.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Components.Settings;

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
            TokenSheetViewModel token => new TokenSheet(token),
            UpdateSheetViewModel update => new UpdateSheet(update),
            PatternsSheetViewModel patterns => new PatternsSheet(patterns),
            _ => throw new ArgumentOutOfRangeException(nameof(sheet), sheet.GetType().Name, "A sheet without a view.")
        };
    }
}
