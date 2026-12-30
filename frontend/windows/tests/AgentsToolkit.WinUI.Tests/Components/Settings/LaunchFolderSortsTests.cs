using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class LaunchFolderSortsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The menu's order: the default folder, one used an hour ago, one without a known use, one used yesterday.</summary>
    private static readonly LaunchFolderRow[] Rows =
    [
        Row(@"D:\Projects\site", null),
        Row(@"D:\Projects\api", Now.AddHours(-1)),
        Row(@"C:\Users\user", null),
        Row(@"D:\Projects\Blog", Now.AddDays(-1))
    ];

    private static LaunchFolderRow Row(string folder, DateTimeOffset? used)
    {
        return new LaunchFolderRow(folder, false, true, used, "", new RelayCommand(() => { }));
    }

    private static string[] Sorted(LaunchFolderSort sort)
    {
        return LaunchFolderSorts.Apply(Rows, sort).Select(row => row.Folder).ToArray();
    }

    [Fact]
    public void The_menu_s_order_stays_until_a_header_is_clicked()
    {
        Assert.Equal(Rows.Select(row => row.Folder), Sorted(LaunchFolderSort.Recent));
    }

    [Fact]
    public void By_folder_case_aside_both_ways()
    {
        Assert.Equal([@"C:\Users\user", @"D:\Projects\api", @"D:\Projects\Blog", @"D:\Projects\site"],
            Sorted(LaunchFolderSort.FolderAscending));
        Assert.Equal([@"D:\Projects\site", @"D:\Projects\Blog", @"D:\Projects\api", @"C:\Users\user"],
            Sorted(LaunchFolderSort.FolderDescending));
    }

    [Fact]
    public void By_last_use_with_the_folders_of_no_known_use_after_in_the_menu_s_order()
    {
        Assert.Equal([@"D:\Projects\api", @"D:\Projects\Blog", @"D:\Projects\site", @"C:\Users\user"],
            Sorted(LaunchFolderSort.UsedNewest));
        Assert.Equal([@"D:\Projects\Blog", @"D:\Projects\api", @"D:\Projects\site", @"C:\Users\user"],
            Sorted(LaunchFolderSort.UsedOldest));
    }
}
