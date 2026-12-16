using System.Text;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Stores;

/// <summary>Skills carried as their folders, and what another agent will not honour of one.</summary>
public class SkillFolderStoreTests
{
    private const string ClaudeSkill =
        "---\nname: deploy\ndescription: Deploys the site\nallowed-tools: Bash(git *)\ncontext: fork\n---\n\n" +
        "Branch: !`git branch --show-current`\n\nDeploy $ARGUMENTS now.\n";

    [Fact]
    public void Skills_are_read_whole_without_hidden_and_skipped_folders_and_folders_without_a_manifest()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("skills", "review", "SKILL.md"), "review");
        dir.Write(Path.Combine("skills", "review", "scripts", "run.sh"), "echo");
        dir.Write(Path.Combine("skills", "synced", "SKILL.md"), "from the account");
        dir.Write(Path.Combine("skills", "synced", ".bucket-1"), "");
        dir.Write(Path.Combine("skills", ".trash", "old", "SKILL.md"), "old");
        dir.Write(Path.Combine("skills", "notes", "README.md"), "no manifest");
        var store = new SkillFolderStore("skills", SkillTraits.ClaudeExtras,
            folder => folder.EnumerateFiles(".bucket-*").Any());

        var skill = Assert.Single(store.ReadItems(dir.Path));

        Assert.Equal("review", skill.Name);
        Assert.Equal(["SKILL.md", "scripts/run.sh"], skill.Files.Select(file => file.Path));
        Assert.Equal("review", skill.ManifestText);
    }

    [Fact]
    public void A_skill_written_replaces_the_folder_of_its_name_and_no_other()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("skills", "review", "SKILL.md"), "old");
        dir.Write(Path.Combine("skills", "review", "old", "stale.txt"), "stale");
        dir.Write(Path.Combine("skills", "own", "SKILL.md"), "own");
        var store = new SkillFolderStore("skills", SkillTraits.None);
        var skill = new PortableSkill("review",
        [
            new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("new")),
            new PortableFile("scripts/run.sh", Encoding.UTF8.GetBytes("echo"))
        ]);
        var backup = dir.Combine("backup");

        Assert.True(store.Has(dir.Path, "review"));
        Assert.False(store.HoldsItem(dir.Path, skill));
        store.BackUp(dir.Path, "review", backup);
        store.WriteItem(dir.Path, skill);

        Assert.Equal("new", File.ReadAllText(dir.Combine("skills", "review", "SKILL.md")));
        Assert.Equal("echo", File.ReadAllText(dir.Combine("skills", "review", "scripts", "run.sh")));
        Assert.False(Directory.Exists(dir.Combine("skills", "review", "old")));
        Assert.Equal("own", File.ReadAllText(dir.Combine("skills", "own", "SKILL.md")));
        Assert.True(store.HoldsItem(dir.Path, skill));
        Assert.Equal("old", File.ReadAllText(Path.Combine(backup, "skills", "review", "SKILL.md")));
        Assert.Equal("stale", File.ReadAllText(Path.Combine(backup, "skills", "review", "old", "stale.txt")));
    }

    [Fact]
    public void Another_agent_is_told_what_it_will_not_honour_of_a_claude_skill()
    {
        var skill = new PortableSkill("deploy", [new PortableFile("SKILL.md", Encoding.UTF8.GetBytes(ClaudeSkill))]);

        var codex = new SkillFolderStore("skills", SkillTraits.CodexMetadata).Notes("", [skill])[0];
        var claude = new SkillFolderStore("skills", SkillTraits.ClaudeExtras).Notes("", [skill])[0];

        Assert.Equal(
        [
            new TransferNote(TransferNoteKind.AgentOnlyFields, "allowed-tools, context"),
            new TransferNote(TransferNoteKind.ShellInjection),
            new TransferNote(TransferNoteKind.AgentVariables)
        ], codex);
        Assert.Empty(claude);
    }

    [Fact]
    public void Codex_s_own_file_beside_a_skill_is_told_to_the_others()
    {
        var skill = new PortableSkill("lint",
        [
            new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("---\nname: lint\ndescription: Lints\n---\nLint.\n")),
            new PortableFile("agents/openai.yaml", Encoding.UTF8.GetBytes("interface: {}\n"))
        ]);

        Assert.Equal([new TransferNote(TransferNoteKind.CodexMetadata)],
            new SkillFolderStore("skills", SkillTraits.ClaudeExtras).Notes("", [skill])[0]);
        Assert.Empty(new SkillFolderStore("skills", SkillTraits.CodexMetadata).Notes("", [skill])[0]);
    }

    [Fact]
    public void A_skill_the_folder_keeps_in_step_with_the_account_is_not_replaced()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("skills", "synced", "SKILL.md"), "from the account");
        dir.Write(Path.Combine("skills", "synced", ".bucket-1"), "");
        dir.Write(Path.Combine("skills", "own", "SKILL.md"), "own");
        var store = new SkillFolderStore("skills", SkillTraits.ClaudeExtras,
            folder => folder.EnumerateFiles(".bucket-*").Any());
        var synced = new PortableSkill("synced", [new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("another"))]);
        var own = new PortableSkill("own", [new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("another"))]);

        var notes = store.Notes(dir.Path, [synced, own]);

        Assert.Equal([new TransferNote(TransferNoteKind.Protected)], notes[0]);
        Assert.Empty(notes[1]);
    }

    [Theory]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData(@"a\b")]
    public void A_name_that_would_leave_the_skills_folder_is_refused(string name)
    {
        using var dir = new TempDir();
        var store = new SkillFolderStore("skills", SkillTraits.None);

        Assert.Throws<IOException>(() =>
            store.WriteItem(dir.Path, new PortableSkill(name, [new PortableFile("SKILL.md", [])])));
    }
}
