using AgentsToolkit.Core.Services.FolderSync.Git;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class GitTrackedExceptionsTests
{
    [Fact]
    public void A_file_in_a_folder_that_is_not_ignored_needs_only_its_own_exception()
    {
        Assert.Equal(["!/tests/.coveragerc"],
            GitTrackedExceptions.Patterns(["tests/.coveragerc"], new HashSet<string>()));
    }

    [Fact]
    public void Ignored_folders_on_the_way_are_opened_once_with_what_else_they_hold_ignored_again()
    {
        var patterns = GitTrackedExceptions.Patterns(["build/sub/b.txt", "build/a.txt", "build/sub/c.txt"],
            new HashSet<string> { "build" });

        Assert.Equal(["!/build/", "/build/*", "!/build/a.txt", "!/build/sub/", "/build/sub/*", "!/build/sub/b.txt",
            "!/build/sub/c.txt"], patterns);
    }

    [Fact]
    public void The_folders_on_the_way_come_top_down_each_once()
    {
        Assert.Equal(["a", "a/b", "c"], GitTrackedExceptions.Ancestors(["a/b/x", "a/y", "c/z", "top"]));
    }

    [Fact]
    public void A_path_s_pattern_characters_are_escaped()
    {
        Assert.Equal(@"docs/\[draft\] \{1\}\*\?\\x", GitTrackedExceptions.Escape(@"docs/[draft] {1}*?\x"));
    }
}
