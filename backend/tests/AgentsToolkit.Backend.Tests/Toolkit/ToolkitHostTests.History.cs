using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Tests.Toolkit;

/// <summary>The toolkit's history through the host (docs/toolkit-history/PLAN.md, H3).</summary>
public sealed partial class ToolkitHostTests
{
    private const string Deploy = "---\nname: deploy\ndescription: Выкладывает\n---\n\nВыложи.\n";

    [Fact]
    public async Task An_edit_is_recorded_with_its_subscription_s_name_and_a_restore_reaches_both_folders()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        Directory.CreateDirectory(Path.Combine(_root, ".codex"));
        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());
        var merge = _host.History(null, 10, null).Records.Single();

        Write(".claude/skills/review/SKILL.md", Review + "\nЕщё раз.\n");
        await Until(() => Read(".codex/skills/review/SKILL.md").Contains("Ещё раз.", StringComparison.Ordinal));
        var edit = _host.History(null, 10, null).Records[0];
        var detail = _host.Change(edit.Id);
        var info = await _host.RestoreAsync(merge.Id, "skills/review");

        Assert.Equal(ToolkitHistoryCause.Merge, merge.Cause);
        Assert.Equal(ToolkitHistoryCause.Pass, edit.Cause);
        Assert.Equal(["local/main"], Assert.Single(edit.Entries).Origins);
        Assert.Equal(new ToolkitHistoryFolder("local/main", "Main"), Assert.Single(edit.Folders));
        Assert.True(detail.CanUndo);
        Assert.Equal(ToolkitTextKind.File, Assert.Single(Assert.Single(detail.Entries).Texts).Kind);
        Assert.Equal(Review, Read(".claude/skills/review/SKILL.md"));
        Assert.Equal(Review, Read(".codex/skills/review/SKILL.md"));
        Assert.Equal(_host.History(null, 1, null).Records[0].Id, info.LastChange);
        Assert.Equal(ToolkitHistoryCause.Restore, _host.History(null, 1, null).Records[0].Cause);
    }

    [Fact]
    public async Task An_undo_through_the_host_removes_an_added_entry_everywhere()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        Directory.CreateDirectory(Path.Combine(_root, ".codex"));
        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());
        Write(".codex/skills/deploy/SKILL.md", Deploy);
        await Until(() => Read(".claude/skills/deploy/SKILL.md").Length > 0);
        var added = _host.History(null, 1, "skills/deploy").Records.Single();

        var undo = await _host.UndoAsync(added.Id);

        Assert.Empty(undo.Left);
        Assert.False(File.Exists(Path.Combine(_root, ".claude", "skills", "deploy", "SKILL.md")));
        Assert.False(File.Exists(Path.Combine(_root, ".codex", "skills", "deploy", "SKILL.md")));
        Assert.Equal(["local/codex"], Assert.Single(added.Entries).Origins);
    }

    [Fact]
    public async Task Turning_off_keeps_the_history_and_clearing_starts_it_from_the_set()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        Directory.CreateDirectory(Path.Combine(_root, ".codex"));
        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());
        var merge = _host.History(null, 10, null).Records.Single();

        var off = await _host.DisableAsync();
        var afterOff = _host.History(null, 10, null);
        var refused = await Assert.ThrowsAsync<BackendException>(() => _host.RestoreAsync(merge.Id, "skills/review"));
        await _host.EnableAsync(new Dictionary<string, string>());
        var cleared = await _host.ClearHistoryAsync();

        Assert.Equal([ToolkitHistoryCause.Off, ToolkitHistoryCause.Merge], afterOff.Records.Select(record => record.Cause));
        Assert.Equal(afterOff.Records[0].Id, off.LastChange);
        Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
        var started = Assert.Single(_host.History(null, 10, null).Records);
        Assert.Equal(ToolkitHistoryCause.Started, started.Cause);
        Assert.Equal(started.Id, cleared.LastChange);
    }

    [Fact]
    public async Task A_request_the_history_cannot_answer_is_refused_as_invalid()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());
        var merge = _host.History(null, 10, null).Records.Single();

        Assert.Equal(BackendErrorCode.InvalidArgument,
            Assert.Throws<BackendException>(() => _host.History(null, 0, null)).Code);
        Assert.Equal(BackendErrorCode.InvalidArgument,
            Assert.Throws<BackendException>(() => _host.History(null, 10, "nothing")).Code);
        Assert.Equal(BackendErrorCode.InvalidArgument,
            Assert.Throws<BackendException>(() => _host.Change("20260101-000000-000-000")).Code);
        Assert.Equal(BackendErrorCode.InvalidArgument,
            (await Assert.ThrowsAsync<BackendException>(() => _host.RestoreAsync(merge.Id, "rules/none"))).Code);
        Assert.Equal(BackendErrorCode.InvalidArgument,
            (await Assert.ThrowsAsync<BackendException>(() => _host.UndoAsync("20260101-000000-000-000"))).Code);
    }
}
