using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Launch.Ide;

namespace AgentsToolkit.Core.Tests.Services.Launch.Ide;

/// <summary>The one-time passes of IDE launches: a terminal the IDE restores and runs again starts nothing.</summary>
public class IdeLaunchPassTests
{
    private const string Id = "0123456789abcdef0123456789abcdef";

    [Fact]
    public void A_pass_is_good_once()
    {
        using var dir = new TempDir();
        var passes = new IdeLaunchPasses(new AppPaths(dir.Path));

        passes.WritePass(Id, DateTimeOffset.UtcNow);

        Assert.True(passes.TakePass(Id, DateTimeOffset.UtcNow));
        Assert.False(passes.TakePass(Id, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void A_launch_the_tray_did_not_ask_for_has_no_pass()
    {
        using var dir = new TempDir();

        Assert.False(new IdeLaunchPasses(new AppPaths(dir.Path)).TakePass(Id, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void A_pass_older_than_its_lifetime_is_used_up_without_counting()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var passes = new IdeLaunchPasses(paths);
        passes.WritePass(Id, DateTimeOffset.UtcNow);

        var later = DateTimeOffset.UtcNow + IdeLaunchPasses.PassLifetime + TimeSpan.FromSeconds(1);

        Assert.False(passes.TakePass(Id, later));
        Assert.Empty(Directory.GetFiles(paths.IdeLaunchesDir));
    }

    [Fact]
    public void A_dropped_launch_takes_its_pass_with_it()
    {
        using var dir = new TempDir();
        var passes = new IdeLaunchPasses(new AppPaths(dir.Path));
        passes.WritePass(Id, DateTimeOffset.UtcNow);

        passes.DropPass(Id);

        Assert.False(passes.TakePass(Id, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Writing_a_pass_sweeps_the_stale_ones()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var passes = new IdeLaunchPasses(paths);
        passes.WritePass("ffffffffffffffffffffffffffffffff", DateTimeOffset.UtcNow);
        File.SetLastWriteTimeUtc(Path.Combine(paths.IdeLaunchesDir, "ffffffffffffffffffffffffffffffff"),
            DateTime.UtcNow - IdeLaunchPasses.PassLifetime - TimeSpan.FromMinutes(1));

        passes.WritePass(Id, DateTimeOffset.UtcNow);

        Assert.Equal([Id], Directory.GetFiles(paths.IdeLaunchesDir).Select(Path.GetFileName));
    }
}
