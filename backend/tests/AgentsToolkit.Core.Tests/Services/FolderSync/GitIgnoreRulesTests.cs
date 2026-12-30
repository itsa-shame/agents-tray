using AgentsToolkit.Core.Services.FolderSync.Git;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class GitIgnoreRulesTests
{
    [Fact]
    public void A_root_s_rules_keep_their_meaning()
    {
        var patterns = GitIgnoreRules.Translate("", "# build\nbin/\n*.log\n/dist\ndocs/api/\n!keep.log\n\n.env  \n");

        Assert.Equal(["bin/", "*.log", "/dist", "/docs/api/", "!keep.log", ".env"], patterns);
    }

    [Fact]
    public void A_subfolder_s_rules_are_anchored_there()
    {
        var patterns = GitIgnoreRules.Translate("web/app", "node_modules/\n/out\nsrc/gen\n!src/gen/keep.ts\n");

        Assert.Equal(["/web/app/**/node_modules/", "/web/app/out", "/web/app/src/gen", "!/web/app/src/gen/keep.ts"],
            patterns);
    }

    [Fact]
    public void Escapes_comments_and_braces_are_read_as_git_reads_them()
    {
        Assert.Equal("#notes", GitIgnoreRules.Pattern("", "\\#notes"));
        Assert.Equal("!important", GitIgnoreRules.Pattern("", "\\!important"));
        Assert.Equal("a\\{b\\}", GitIgnoreRules.Pattern("", "a{b}"));
        Assert.Equal("trailing\\ ", GitIgnoreRules.Pattern("", "trailing\\ "));
        Assert.Null(GitIgnoreRules.Pattern("", "# a comment"));
        Assert.Null(GitIgnoreRules.Pattern("", "   "));
        Assert.Null(GitIgnoreRules.Pattern("", "/"));
        Assert.Null(GitIgnoreRules.Pattern("", "[unclosed"));
        Assert.Equal("/**/build", GitIgnoreRules.Pattern("", "**/build"));
        Assert.Equal("cr", GitIgnoreRules.Pattern("", "cr\r"));
    }
}
