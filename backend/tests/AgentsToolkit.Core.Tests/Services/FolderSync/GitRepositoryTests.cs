using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Copies;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Core.Tests.IO;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

/// <summary>The exchange's git on real repositories in scratch folders (skipped where this computer has no git).</summary>
public sealed class GitRepositoryTests : IDisposable
{
    private readonly GitRunner? _git;
    private readonly TempDir _temp = new();

    public GitRepositoryTests()
    {
        _git = GitExecutable.Find() is { } git
            ? new GitRunner(git, _temp.Combine("no-hooks"), limit => new ProcessCommandRunner(limit),
                new Dictionary<string, string?>
                {
                    ["GIT_CONFIG_NOSYSTEM"] = "1", ["GIT_CONFIG_GLOBAL"] = _temp.Combine("gitconfig"), ["XDG_CONFIG_HOME"] = null
                })
            : null;
    }

    public void Dispose()
    {
        FolderLinks.RemoveAll(_temp.Path);
        foreach (var file in Directory.EnumerateFiles(_temp.Path, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        _temp.Dispose();
    }

    private GitRepository Repo(string name, bool crlf = false)
    {
        var folder = _temp.Combine(name);
        Directory.CreateDirectory(folder);
        _git!.Check(folder, "init", "-q", "-b", "main");
        _git.Check(folder, "config", "user.name", "Test User");
        _git.Check(folder, "config", "user.email", "user@example.com");
        _git.Check(folder, "config", "core.autocrlf", crlf ? "true" : "false");
        var eol = crlf ? "\r\n" : "\n";
        _temp.Write(Path.Combine(name, "README.md"), "# Site" + eol + "text" + eol);
        _temp.Write(Path.Combine(name, ".gitignore"), "bin/" + eol + "*.log" + eol);
        _temp.Write(Path.Combine(name, "web", ".gitignore"), "dist" + eol + "!dist/keep" + eol);
        _temp.Write(Path.Combine(name, "bin", "app.dll"), "output");
        _git.Check(folder, "add", "-A");
        _git.Check(folder, "commit", "-q", "-m", "first");
        return new GitRepository(folder, _git);
    }

    [Fact]
    public void A_repository_s_refs_with_head_on_its_branch_and_a_fresh_one_has_no_head_yet()
    {
        if (_git is null) return;

        var repo = Repo("site");
        _git.Check(repo.Folder, "tag", "v1");
        Directory.CreateDirectory(_temp.Combine("fresh"));
        _git.Check(_temp.Combine("fresh"), "init", "-q");

        var refs = repo.Refs();
        var fresh = new GitRepository(_temp.Combine("fresh"), _git).Refs();

        Assert.Equal("ref:refs/heads/main", refs.Refs[CopyRefs.Head]);
        Assert.True(FolderMapping.IsObjectId(refs.Refs["refs/heads/main"]));
        Assert.Equal(refs.Refs["refs/heads/main"], refs.Refs["refs/tags/v1"]);
        Assert.Null(refs.Busy);
        Assert.Empty(fresh.Refs);
        Assert.True(repo.IsTopLevel());
        Directory.CreateDirectory(_temp.Combine("site", "web"));
        Assert.False(new GitRepository(_temp.Combine("site", "web"), _git).IsTopLevel());
    }

    [Fact]
    public void A_repository_reached_through_a_link_is_still_its_top_and_a_linked_subfolder_is_not()
    {
        if (_git is null) return;

        var repo = Repo("site");
        FolderLinks.Make(_temp.Combine("links", "site"), repo.Folder);
        FolderLinks.Make(_temp.Combine("links", "web"), Path.Combine(repo.Folder, "web"));

        Assert.True(new GitRepository(_temp.Combine("links", "site"), _git).IsTopLevel());
        Assert.False(new GitRepository(_temp.Combine("links", "web"), _git).IsTopLevel());
        Assert.Equal(repo.Refs().Refs, new GitRepository(_temp.Combine("links", "site"), _git).Refs().Refs);
    }

    [Fact]
    public void A_move_is_guarded_by_its_old_value_and_the_checked_out_branch_s_index_follows()
    {
        if (_git is null) return;

        var repo = Repo("site");
        var first = repo.Refs().Refs["refs/heads/main"];
        _temp.Write(Path.Combine("site", "second.txt"), "two");
        _git.Check(repo.Folder, "add", "-A");
        _git.Check(repo.Folder, "commit", "-q", "-m", "second");
        var second = repo.Refs().Refs["refs/heads/main"];

        var outcome = repo.Move([
            new RefMove("refs/heads/main") { From = second, To = first },
            new RefMove("refs/heads/other") { From = second, To = first },
            new RefMove("refs/heads/feature") { To = second },
            new RefMove(CopyRefs.Head) { From = "ref:refs/heads/main", To = "ref:refs/heads/feature" }
        ]);

        Assert.Equal(["refs/heads/main", "refs/heads/feature", CopyRefs.Head], outcome.Moved);
        Assert.Equal(["refs/heads/other"], outcome.Refused);
        Assert.Equal("ref:refs/heads/feature", repo.Refs().Refs[CopyRefs.Head]);
        Assert.Equal("", _git.Check(repo.Folder, "status", "--porcelain").Trim());
    }

    [Fact]
    public void An_open_rebase_or_merge_is_what_makes_the_exchange_wait()
    {
        if (_git is null) return;

        var repo = Repo("site");
        Directory.CreateDirectory(_temp.Combine("site", ".git", "rebase-merge"));

        Assert.Equal("rebase-merge", repo.Busy());
        Assert.Equal("rebase-merge", repo.Refs().Busy);
    }

    [Fact]
    public void The_tray_s_refs_go_by_their_prefix_and_ancestry_is_read()
    {
        if (_git is null) return;

        var repo = Repo("site");
        var head = repo.Refs().Refs["refs/heads/main"];
        repo.SetRef("refs/agents-tray/build/heads/main", head);
        repo.SetRef("refs/agents-tray/build/tags/v1", head);

        repo.DeleteRefs("refs/agents-tray/build/");

        Assert.Equal("", _git.Check(repo.Folder, "for-each-ref", "refs/agents-tray/").Trim());
        Assert.True(repo.IsAncestor(head, head));
        Assert.Equal(("Test User", "user@example.com"), repo.Identity());
    }

    [Fact]
    public void Git_s_rules_become_patterns_and_the_paths_it_ignores_now_are_listed()
    {
        if (_git is null) return;

        var repo = Repo("site");
        _temp.Write(Path.Combine("site", "debug.log"), "log");
        _temp.Write(Path.Combine("site", ".git", "info", "exclude"), "secret.txt\n");

        var ignores = new GitIgnores(repo.Folder, _git, _temp.Combine("home"));

        Assert.Equal(["secret.txt", "bin/", "*.log", "/web/**/dist", "!/web/dist/keep"], ignores.Rules());
        Assert.Equal(["bin/", "debug.log"], ignores.IgnoredNow(10));
    }

    [Fact]
    public void Files_git_tracks_although_a_rule_matches_them_are_brought_back_after_the_rules()
    {
        if (_git is null) return;

        var repo = Repo("tracked");
        _temp.Write(Path.Combine("tracked", "bin", "keep.txt"), "tracked under an ignored folder");
        _temp.Write(Path.Combine("tracked", "bin", "sub", "deep.txt"), "deeper");
        _temp.Write(Path.Combine("tracked", "tests", "trace.log"), "tracked, a rule's name");
        _git.Check(repo.Folder, "add", "-f", "bin/keep.txt", "bin/sub/deep.txt", "tests/trace.log");
        _git.Check(repo.Folder, "commit", "-q", "-m", "tracked although ignored");

        var rules = new GitIgnores(repo.Folder, _git, _temp.Combine("home")).Rules();

        Assert.Equal(["bin/", "*.log", "/web/**/dist", "!/web/dist/keep", "!/bin/", "/bin/*", "!/bin/keep.txt", "!/bin/sub/",
            "/bin/sub/*", "!/bin/sub/deep.txt", "!/tests/trace.log"], rules);
    }

    [Fact]
    public void A_crlf_tree_is_asked_about_and_switched_to_lf_only_without_uncommitted_changes()
    {
        if (_git is null) return;

        var lf = Repo("lf");
        var crlf = Repo("crlf", crlf: true);
        Assert.Null(new GitLineEndings(lf, _git).Facts());
        var facts = new GitLineEndings(crlf, _git).Facts()!;
        Assert.True(facts.Files >= 2);
        Assert.False(facts.Uncommitted);

        _temp.Write(Path.Combine("crlf", "README.md"), "changed\r\n");
        Assert.Contains("README.md", new GitLineEndings(crlf, _git).SwitchToLf());
        _git.Check(crlf.Folder, "checkout", "--", "README.md");

        Assert.Null(new GitLineEndings(crlf, _git).SwitchToLf());
        Assert.DoesNotContain('\r', File.ReadAllText(_temp.Combine("crlf", "README.md")));
        Assert.Equal("false", crlf.Config("core.autocrlf"));
        Assert.Equal("lf", crlf.Config("core.eol"));
        Assert.Null(new GitLineEndings(crlf, _git).Facts());
    }

    [Fact]
    public void A_server_s_copy_is_set_up_its_refs_moved_its_incoming_refs_dropped_its_paths_moved_aside_and_removed()
    {
        if (_git is null) return;

        var copies = new ServerCopies(new ServerProjects(_temp.Combine("home")), _git, _temp.Combine("aside"),
            TimeProvider.System);
        var setup = new CopySetup(true, LineEndingChoice.Crlf) { UserName = "Test User", UserEmail = "user@example.com" };

        var folder = copies.Prepare("site-0a1b2c3d", setup);
        var copy = new GitRepository(folder, _git);
        Assert.Equal("true", copy.Config("receive.shallowUpdate"));
        Assert.Equal("true", copy.Config("core.autocrlf"));
        Assert.Equal("Test User", copy.Config("user.name"));
        Assert.Empty(copies.Refs("site-0a1b2c3d").Refs);

        var local = Repo("local");
        var head = local.Refs().Refs["refs/heads/main"];
        _git.Check(local.Folder, "push", "-q", folder, $"{head}:{ServerCopies.IncomingRefs}0");
        File.Copy(_temp.Combine("local", "README.md"), Path.Combine(folder, "README.md"));
        var moved = copies.Move("site-0a1b2c3d",
        [
            new RefMove("refs/heads/main") { To = head },
            new RefMove(CopyRefs.Head) { To = "ref:refs/heads/main" }
        ]);

        Assert.Equal(["refs/heads/main", CopyRefs.Head], moved.Moved);
        Assert.Equal("", _git.Check(folder, "for-each-ref", ServerCopies.IncomingRefs).Trim());
        Assert.Equal("ref:refs/heads/main", copies.Refs("site-0a1b2c3d").Refs[CopyRefs.Head]);
        var aside = copies.SetAsideInCopy("site-0a1b2c3d", "README.md");
        Assert.StartsWith(_temp.Combine("aside", "site-0a1b2c3d"), aside, StringComparison.Ordinal);
        copies.Remove("site-0a1b2c3d");
        Assert.False(Directory.Exists(folder));
        Assert.Throws<ArgumentException>(() => copies.Prepare("../escape", setup));
        Assert.Throws<ArgumentException>(() => copies.Move("site-0a1b2c3d", [new RefMove("--upload-pack=x") { To = head }]));
        Assert.Throws<ArgumentException>(() => copies.Move("site-0a1b2c3d", [new RefMove("refs/heads/main") { To = "-x" }]));
    }
}
