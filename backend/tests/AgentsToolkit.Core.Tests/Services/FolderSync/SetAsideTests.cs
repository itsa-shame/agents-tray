using AgentsToolkit.Core.Services.FolderSync.Helpers;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class SetAsideTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_file_and_a_folder_are_moved_aside_under_the_time_and_their_path()
    {
        using var temp = new TempDir();
        temp.Write("site/c/both.txt", "here");
        temp.Write("site/c/type.txt/inner.txt", "a folder");

        var file = SetAside.Move(temp.Combine("site"), "c/both.txt", temp.Combine("aside"), Now);
        var folder = SetAside.Move(temp.Combine("site"), "c/type.txt", temp.Combine("aside"), Now);

        Assert.Equal(temp.Combine("aside", "20261117-120320-000", "c", "both.txt"), file);
        Assert.Equal("here", File.ReadAllText(file));
        Assert.True(File.Exists(Path.Combine(folder, "inner.txt")));
        Assert.False(File.Exists(temp.Combine("site", "c", "both.txt")));
        Assert.False(Directory.Exists(temp.Combine("site", "c", "type.txt")));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/etc/passwd")]
    [InlineData("a/./b")]
    [InlineData("")]
    [InlineData("c:\\x")]
    public void A_path_that_leaves_the_folder_is_refused(string path)
    {
        using var temp = new TempDir();

        Assert.False(SetAside.IsInside(path));
        Assert.Throws<ArgumentException>(() => SetAside.Move(temp.Path, path, temp.Combine("aside"), Now));
    }

    [Fact]
    public void Nothing_at_the_path_is_said_so()
    {
        using var temp = new TempDir();

        Assert.Throws<FileNotFoundException>(() => SetAside.Move(temp.Path, "gone.txt", temp.Combine("aside"), Now));
        Assert.True(SetAside.IsInside("src/app.ts"));
    }
}
