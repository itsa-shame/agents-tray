using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Sandbox.Emulators.Tools;

namespace AgentsToolkit.Sandbox.Tests.Emulators;

/// <summary>The stand-in's files as the tray's own code reads them: its configuration and its pinned version.</summary>
public class MemoryStoreEmulatorTests
{
    [Fact]
    public void The_stand_ins_configuration_is_one_the_tray_reads_and_keeps_as_its_own()
    {
        var text = MemoryStoreEmulator.ConfigText();

        Assert.Equal(MemoryStoreEmulator.DefaultPort, MemoryConfigFile.Port(text));
        var kept = MemoryConfigFile.With(text, 50123);
        Assert.Equal(50123, MemoryConfigFile.Port(kept));
        Assert.Contains("embedding_provider = \"none\"", kept);
        Assert.Contains("backfill_on_start = false", kept);
        Assert.True(kept.IndexOf("backfill_on_start = false", StringComparison.Ordinal) <
                    kept.IndexOf("[auth]", StringComparison.Ordinal));
        Assert.Contains("bearer_token_file = \"auth-tokens/default\"", kept);
    }

    [Fact]
    public void A_page_is_kept_under_its_workspace_and_project_with_its_title_kind_and_tags_above_the_text()
    {
        var data = Path.Combine("data", "memory");

        Assert.Equal(Path.Combine(data, "wiki", "default", "site", "imported", "claude", "sql-style.md"),
            MemoryStoreEmulator.PageFile(data, "default", "site", "imported/claude/sql-style.md"));
        Assert.Equal("---\ntitle: sql-style\nkind: rule\ntags: [claude-memory, feedback]\n---\n\nUse acronyms.\n",
            MemoryStoreEmulator.PageText("sql-style", "rule", ["claude-memory", "feedback"], "Use acronyms.\n"));
    }

    [Fact]
    public void The_stand_in_plays_the_version_the_tray_pins()
    {
        Assert.Equal(MemoryRelease.Version, MemoryStoreEmulator.Version);
    }
}
