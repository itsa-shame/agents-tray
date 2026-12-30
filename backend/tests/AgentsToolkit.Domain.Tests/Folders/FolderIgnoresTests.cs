using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Domain.Tests.Folders;

public sealed class FolderIgnoresTests
{
    [Theory]
    [InlineData("bin/", true)]
    [InlineData("/web/**/dist", true)]
    [InlineData("!/.env.example", true)]
    [InlineData("a\\[b", true)]
    [InlineData("", false)]
    [InlineData("!", false)]
    [InlineData("/", false)]
    [InlineData("//", false)]
    [InlineData("[unclosed", false)]
    [InlineData("{a,b", false)]
    [InlineData("two\nlines", false)]
    [InlineData("   ", false)]
    public void A_pattern_is_one_Mutagen_reads(string pattern, bool valid)
    {
        Assert.Equal(valid, FolderIgnores.IsValid(pattern));
    }

    [Fact]
    public void Git_s_folders_and_files_come_first_then_git_s_rules_then_the_own_patterns()
    {
        Assert.Equal([".git", "bin/", "!bin/keep"], FolderIgnores.Effective(["bin/"], ["!bin/keep"]));
        Assert.All(FolderIgnores.Default, pattern => Assert.True(FolderIgnores.IsValid(pattern)));
        Assert.Contains(".env", FolderIgnores.Default);
    }

    [Fact]
    public void A_state_compares_its_lists_by_value()
    {
        var one = new FolderState("build", "/home/user/site", "/home/agents-toolkit/projects/site-0a1b2c3d",
            FolderActivity.InStep) { GitIgnores = ["bin/"], Problems = [new FolderProblem(FolderProblemKind.History, "x")] };
        var two = one with { GitIgnores = ["bin/"], Problems = [new FolderProblem(FolderProblemKind.History, "x")] };

        Assert.Equal(one, two);
        Assert.NotEqual(one, two with { Ignores = ["dist/"] });
        Assert.True(one.IsOf("build", "/home/user/site"));
    }
}
