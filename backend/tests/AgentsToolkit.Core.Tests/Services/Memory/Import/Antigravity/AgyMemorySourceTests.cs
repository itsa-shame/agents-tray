using AgentsToolkit.Core.Services.Memory.Import.Antigravity;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Tests.Services.Memory.Import.Antigravity;

/// <summary>Antigravity's knowledge items read from a scratch <c>.gemini</c> folder.</summary>
public sealed class AgyMemorySourceTests
{
    private const string Metadata = """{"title":"Deploy of the site","summary":"How the site is deployed.","references":[]}""";

    [Fact]
    public void A_folder_without_knowledge_has_no_notes()
    {
        using var temp = new TempDir();
        temp.Write(Path.Combine("gemini", "antigravity-cli", "knowledge", "knowledge.lock"), "");
        Directory.CreateDirectory(temp.Combine("gemini", "antigravity-cli", "knowledge", "empty-topic", "artifacts"));

        Assert.Empty(new AgyMemorySource().Read(temp.Combine("gemini")));
        Assert.Empty(new AgyMemorySource().Read(temp.Combine("missing")));
    }

    [Fact]
    public void A_topic_is_a_note_with_its_title_its_summary_and_its_artifacts_under_their_names()
    {
        using var temp = new TempDir();
        var topic = Path.Combine("gemini", "antigravity", "knowledge", "Site Deploy");
        temp.Write(Path.Combine(topic, "metadata.json"), Metadata);
        temp.Write(Path.Combine(topic, "artifacts", "steps.md"), "Run the release job.\r\n");
        temp.Write(Path.Combine(topic, "artifacts", "notes", "rollback.md"), "Revert the tag.\n");
        temp.Write(Path.Combine(topic, "artifacts", "diagram.png"), "not text");

        var note = Assert.Single(new AgyMemorySource().Read(temp.Combine("gemini")));

        Assert.Equal(("knowledge", "Site Deploy", "Deploy of the site", "How the site is deployed."),
            (note.Type, note.Slug, note.Name, note.Description));
        Assert.Equal("## notes/rollback.md\n\nRevert the tag.\n\n## steps.md\n\nRun the release job.", note.Body);
        Assert.Null(note.WorkingFolder);
        Assert.Equal(MemoryImportGroup.AllProjects, note.FallbackProject);
        Assert.Equal(temp.Combine(topic), note.Source);
    }

    [Fact]
    public void A_topic_without_metadata_is_named_after_its_folder_and_one_that_is_not_json_too()
    {
        using var temp = new TempDir();
        temp.Write(Path.Combine("gemini", "antigravity-cli", "knowledge", "plain", "artifacts", "a.md"), "Text.\n");
        temp.Write(Path.Combine("gemini", "antigravity-cli", "knowledge", "broken", "metadata.json"), "{not json");
        temp.Write(Path.Combine("gemini", "antigravity-cli", "knowledge", "broken", "artifacts", "a.md"), "Text.\n");

        var notes = new AgyMemorySource().Read(temp.Combine("gemini"));

        Assert.Equal([("broken", ""), ("plain", "")], notes.Select(note => (note.Name, note.Description)));
        Assert.Equal(("", ""), AgyMemorySource.Describe("[1]"));
        Assert.Equal(("T", ""), AgyMemorySource.Describe("""{"title":" T ","summary":7}"""));
    }

    [Fact]
    public void A_topic_several_clients_hold_counts_once_the_one_written_last()
    {
        using var temp = new TempDir();
        var cli = Path.Combine("gemini", "antigravity-cli", "knowledge", "deploy", "artifacts", "a.md");
        var ide = Path.Combine("gemini", "antigravity-ide", "knowledge", "deploy", "artifacts", "a.md");
        temp.Write(cli, "From the CLI.\n");
        temp.Write(ide, "From the IDE.\n");
        File.SetLastWriteTimeUtc(temp.Combine(cli), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(temp.Combine(ide), new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));

        var note = Assert.Single(new AgyMemorySource().Read(temp.Combine("gemini")));

        Assert.Equal("## a.md\n\nFrom the IDE.", note.Body);
    }
}
