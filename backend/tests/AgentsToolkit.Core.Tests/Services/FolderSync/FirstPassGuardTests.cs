using AgentsToolkit.Core.Services.FolderSync.Helpers;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public class FirstPassGuardTests
{
    [Theory]
    [InlineData(12, 0)]
    [InlineData(1, 0)]
    [InlineData(100, 49)]
    [InlineData(10, 4)]
    public void A_local_folder_that_lost_most_of_its_files_or_all_is_a_loss(long baseline, long now)
    {
        Assert.True(FirstPassGuard.Lost(baseline, now));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(12, 12)]
    [InlineData(12, 30)]
    [InlineData(100, 51)]
    [InlineData(8, 4)]
    [InlineData(6, 2)]
    public void A_few_files_gone_or_half_kept_is_none(long baseline, long now)
    {
        Assert.False(FirstPassGuard.Lost(baseline, now));
    }
}
