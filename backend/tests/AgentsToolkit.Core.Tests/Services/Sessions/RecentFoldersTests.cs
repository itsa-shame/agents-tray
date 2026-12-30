using AgentsToolkit.Core.Services.Sessions.Helpers;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class RecentFoldersTests
{
    private static string Line(string project)
    {
        return
            $$"""{"display":"hi","pastedContents":{},"timestamp":1,"project":"{{project.Replace("\\", "\\\\")}}","sessionId":"x"}""";
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Newest_distinct_existing_folders_first()
    {
        var lines = new[]
        {
            Line(@"D:\Projects\old"),
            Line(@"C:\Users\user"),
            "broken",
            Line(@"D:\Projects\gone"),
            Line(@"d:\projects\OLD"),
            Line(@"D:\Projects\site")
        };
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { @"D:\Projects\old", @"C:\Users\user", @"D:\Projects\site" };

        var folders = RecentFolders.FromHistory(lines, 10, existing.Contains);

        Assert.Equal([@"D:\Projects\site", @"d:\projects\OLD", @"C:\Users\user"], folders);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Respects_the_limit()
    {
        var lines = Enumerable.Range(0, 20).Select(i => Line($@"D:\Projects\p{i}"));
        Assert.Equal(3, RecentFolders.FromHistory(lines, 3, _ => true).Count);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Reads_the_tail_of_a_history_file()
    {
        using var dir = new TempDir();
        var path = dir.Write("history.jsonl",
            string.Join("\n", Enumerable.Range(0, 2000).Select(i => Line($@"D:\Projects\p{i % 7}"))));

        var folders = RecentFolders.Read(path, 3, _ => true, 4096);

        // The last line is i = 1999, and 1999 % 7 == 4.
        Assert.Equal([@"D:\Projects\p4", @"D:\Projects\p3", @"D:\Projects\p2"], folders);
    }

    [Fact]
    public void A_missing_history_file_is_empty()
    {
        Assert.Empty(RecentFolders.Read(@"Z:\nope\history.jsonl", 5, _ => true));
    }
}