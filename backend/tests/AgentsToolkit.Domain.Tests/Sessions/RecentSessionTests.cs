using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Domain.Tests.Sessions;

public class RecentSessionTests
{
    [Trait("Paths", "Windows")]
    [Fact]
    public void Recent_sessions_name_their_folder()
    {
        var recent = new RecentSession("abc", "Title", @"D:\Projects\site\", DateTimeOffset.UnixEpoch);
        Assert.Equal("site", recent.FolderName);
        Assert.Equal(@"C:\", ActiveSession.FolderNameOf(@"C:\"));
    }
}