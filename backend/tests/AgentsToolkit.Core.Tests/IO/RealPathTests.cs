using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.IO;

/// <summary>Real paths through links (symbolic links; junctions on Windows) on scratch folders.</summary>
public sealed class RealPathTests : IDisposable
{
    private readonly TempDir _temp = new();

    public void Dispose()
    {
        FolderLinks.RemoveAll(_temp.Path);
        _temp.Dispose();
    }

    [Fact]
    public void A_folder_through_a_link_and_its_target_are_the_same_folder()
    {
        var target = _temp.Combine("real", "projects");
        Directory.CreateDirectory(Path.Combine(target, "site"));
        var link = _temp.Combine("links", "projects");
        FolderLinks.Make(link, target);

        Assert.Equal(RealPath.Of(Path.Combine(target, "site")), RealPath.Of(Path.Combine(link, "site")));
        Assert.True(RealPath.Same(Path.Combine(link, "site") + Path.DirectorySeparatorChar, Path.Combine(target, "site"), Host.Current));
        Assert.False(RealPath.Same(link, Path.Combine(target, "site"), Host.Current));
    }

    [Fact]
    public void A_link_to_a_link_and_a_path_not_there_resolve_as_far_as_they_go()
    {
        var target = _temp.Combine("real");
        Directory.CreateDirectory(target);
        FolderLinks.Make(_temp.Combine("one"), target);
        FolderLinks.Make(_temp.Combine("two"), _temp.Combine("one"));

        Assert.Equal(RealPath.Of(target), RealPath.Of(_temp.Combine("two")));
        Assert.Equal(Path.Combine(RealPath.Of(target), "missing", "deeper"), RealPath.Of(_temp.Combine("two", "missing", "deeper")));
    }

    [Fact]
    public void A_relative_link_resolves_from_its_own_folder()
    {
        if (OperatingSystem.IsWindows()) return; // a junction's target is always absolute

        Directory.CreateDirectory(_temp.Combine("data", "real"));
        Directory.CreateSymbolicLink(_temp.Combine("data", "alias"), "real");

        Assert.Equal(RealPath.Of(_temp.Combine("data", "real")), RealPath.Of(_temp.Combine("data", "alias")));
    }

    [Fact]
    public void The_systems_temp_folder_is_its_real_path()
    {
        var temp = Path.GetTempPath();

        Assert.True(RealPath.Same(temp, RealPath.Of(temp), Host.Current));
        if (OperatingSystem.IsMacOS()) Assert.StartsWith("/private/", RealPath.Of(temp), StringComparison.Ordinal);
    }
}
