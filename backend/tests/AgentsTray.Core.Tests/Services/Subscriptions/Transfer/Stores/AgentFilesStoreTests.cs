using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Stores;

/// <summary>Subagents kept as a file each: Claude Code's and Antigravity's Markdown, Codex's TOML.</summary>
public class AgentFilesStoreTests
{
    private const string ClaudeReviewer = """
        ---
        name: reviewer
        description: Проверяет код, затем тесты
        model: opus
        tools: Read, Grep
        ---

        Ты проверяешь изменения.
        Пиши кратко.

        """;

    private readonly AgentFilesStore _claude = new("agents", new MarkdownAgentFormat("claude-agent", true, null));
    private readonly AgentFilesStore _codex = new("agents", new CodexAgentFormat());
    private readonly AgentFilesStore _agy = new(Path.Combine("config", "agents"), new MarkdownAgentFormat("agy-agent", false, "agent.md"));

    [Fact]
    public void Claude_agents_are_read_from_subfolders_by_their_names_and_a_file_that_is_no_agent_is_left_out()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("agents", "review.md"), ClaudeReviewer);
        dir.Write(Path.Combine("agents", "team", "docs.md"), "---\nname: docs-writer\ndescription: \"Writes docs, short ones\"\n---\nWrite.\n");
        dir.Write(Path.Combine("agents", "README.md"), "# My agents\n");

        var agents = _claude.ReadItems(dir.Path);

        Assert.Equal(["docs-writer", "reviewer"], agents.Select(agent => agent.Name));
        Assert.Equal("Writes docs, short ones", agents[0].Description);
        var reviewer = agents[1];
        Assert.Equal("Проверяет код, затем тесты", reviewer.Description);
        Assert.Equal("Ты проверяешь изменения.\nПиши кратко.\n", reviewer.Instructions);
        Assert.Equal(["model", "tools"], reviewer.Extras);
        Assert.True(_claude.Has(dir.Path, "reviewer"));
        Assert.False(_claude.Has(dir.Path, "review"));
    }

    [Fact]
    public void A_codex_agent_gives_its_three_keys_and_names_its_own_settings()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("agents", "pr.toml"), """"
            name = "pr_explorer"
            description = "Maps the code paths a change touches"
            model = "gpt-5.5"
            developer_instructions = """
            Read only.
            """
            [features]
            shell_tool = false
            """");
        dir.Write(Path.Combine("agents", "half.toml"), "name = \"half\"\ndescription = \"No instructions\"\n");

        var agent = Assert.Single(_codex.ReadItems(dir.Path));

        Assert.Equal("pr_explorer", agent.Name);
        Assert.Equal("Maps the code paths a change touches", agent.Description);
        Assert.Equal("Read only.\n", agent.Instructions);
        Assert.Equal(["model", "features"], agent.Extras);
    }

    [Fact]
    public void Antigravity_agents_are_files_or_folders_one_level_deep()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("config", "agents", "flat.md"), "---\nname: flat\ndescription: A file\n---\nOne.\n");
        dir.Write(Path.Combine("config", "agents", "own", "agent.md"), "---\nname: own\ndescription: A folder\n---\nTwo.\n");
        dir.Write(Path.Combine("config", "agents", "deep", "more", "agent.md"), "---\nname: deep\ndescription: Too deep\n---\n");

        Assert.Equal(["flat", "own"], _agy.ReadItems(dir.Path).Select(agent => agent.Name));
    }

    [Fact]
    public void An_agent_goes_claude_to_codex_to_antigravity_and_back_with_its_text()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("claude", "agents", "review.md"), ClaudeReviewer);
        var original = Assert.Single(_claude.ReadItems(dir.Combine("claude")));

        _codex.WriteItem(dir.Combine("codex"), original);
        var fromCodex = Assert.Single(_codex.ReadItems(dir.Combine("codex")));
        _agy.WriteItem(dir.Combine("agy"), fromCodex);
        var fromAgy = Assert.Single(_agy.ReadItems(dir.Combine("agy")));
        _claude.WriteItem(dir.Combine("back"), fromAgy);
        var back = Assert.Single(_claude.ReadItems(dir.Combine("back")));

        Assert.Equal("name = 'reviewer'\ndescription = 'Проверяет код, затем тесты'\n" +
                     "developer_instructions = '''\nТы проверяешь изменения.\nПиши кратко.\n'''\n",
            File.ReadAllText(Path.Combine(dir.Combine("codex"), "agents", "reviewer.toml")));
        Assert.Equal("---\nname: reviewer\ndescription: \"Проверяет код, затем тесты\"\n---\n\nТы проверяешь изменения.\nПиши кратко.\n",
            File.ReadAllText(Path.Combine(dir.Combine("agy"), "config", "agents", "reviewer.md")));
        Assert.Equal((original.Name, original.Description), (back.Name, back.Description));
        Assert.Equal(original.Instructions.TrimEnd(), back.Instructions.TrimEnd());
        Assert.Empty(back.Extras);
    }

    [Fact]
    public void What_only_the_source_agent_knows_is_told_and_an_agent_of_the_same_kind_is_copied_whole()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("one", "agents", "review.md"), ClaudeReviewer);
        var agent = Assert.Single(_claude.ReadItems(dir.Combine("one")));

        var codexNotes = _codex.Notes(dir.Combine("codex"), [agent]);
        var claudeNotes = _claude.Notes(dir.Combine("two"), [agent]);
        _claude.WriteItem(dir.Combine("two"), agent);

        Assert.Equal([new TransferNote(TransferNoteKind.AgentOnlyFields, "model, tools")], codexNotes[0]);
        Assert.Empty(claudeNotes[0]);
        Assert.Equal(ClaudeReviewer, File.ReadAllText(Path.Combine(dir.Combine("two"), "agents", "reviewer.md")));
        Assert.True(_claude.HoldsItem(dir.Combine("two"), agent));
    }

    [Fact]
    public void An_agent_from_another_kind_is_written_over_the_folders_own_file_which_keeps_its_settings()
    {
        using var dir = new TempDir();
        var file = dir.Write(Path.Combine("codex", "agents", "my-reviewer.toml"),
            "# mine\nmodel = \"gpt-5.5\"\nname = \"reviewer\"\ndescription = \"Old\"\ndeveloper_instructions = \"Old text\"\n[features]\nshell_tool = false\n");
        dir.Write(Path.Combine("claude", "agents", "review.md"), ClaudeReviewer);
        var agent = Assert.Single(_claude.ReadItems(dir.Combine("claude")));

        Assert.False(_codex.HoldsItem(dir.Combine("codex"), agent));
        _codex.WriteItem(dir.Combine("codex"), agent);

        Assert.Equal("# mine\nmodel = \"gpt-5.5\"\nname = \"reviewer\"\ndescription = 'Проверяет код, затем тесты'\n" +
                     "developer_instructions = '''\nТы проверяешь изменения.\nПиши кратко.\n'''\n[features]\nshell_tool = false\n",
            File.ReadAllText(file));
        Assert.Single(Directory.GetFiles(Path.Combine(dir.Combine("codex"), "agents")));
        Assert.True(_codex.HoldsItem(dir.Combine("codex"), agent));
    }

    [Fact]
    public void A_new_agent_whose_file_name_is_taken_by_a_file_that_is_no_agent_gets_a_numbered_file()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("claude", "agents", "reviewer.md"), "Notes about reviews\n");
        var agent = new PortableAgent("reviewer", "Reviews", "Text\n");

        _claude.WriteItem(dir.Combine("claude"), agent);

        Assert.Equal("Notes about reviews\n", File.ReadAllText(Path.Combine(dir.Combine("claude"), "agents", "reviewer.md")));
        Assert.Equal("---\nname: reviewer\ndescription: Reviews\n---\n\nText\n",
            File.ReadAllText(Path.Combine(dir.Combine("claude"), "agents", "reviewer-2.md")));
    }

    [Fact]
    public void A_backup_keeps_the_agents_file_under_its_path()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("home", "agents", "team", "review.md"), ClaudeReviewer);

        _claude.BackUp(dir.Combine("home"), "reviewer", dir.Combine("backup"));

        Assert.Equal(ClaudeReviewer, File.ReadAllText(Path.Combine(dir.Combine("backup"), "agents", "team", "review.md")));
    }

    [Fact]
    public void A_codex_agent_file_that_is_not_toml_is_an_error_that_names_it()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("agents", "broken.toml"), "name = \"open\n");

        var error = Assert.Throws<IOException>(() => _codex.ReadItems(dir.Path));

        Assert.Contains("broken.toml", error.Message, StringComparison.Ordinal);
    }
}
