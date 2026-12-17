using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Protocol.Tests.Json;

/// <summary>What a copy between agents reports (docs/protocol/samples.md shows the same).</summary>
public static class TransferSamples
{
    /// <summary>
    ///     From a Claude Code and a Codex subscription into an Antigravity one: a skill replaced, a rule added with a
    ///     note, a second skill of the same name left out, a server the target cannot have.
    /// </summary>
    public static TransferReport Report { get; } = new(
    [
        new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Replaced, "main")
        {
            Notes = [new TransferNote(TransferNoteKind.AgentOnlyFields, "allowed-tools, context")]
        },
        new TransferChange(TransferKind.Rules, "api", SyncChangeKind.Added, "main")
        {
            Notes = [new TransferNote(TransferNoteKind.TooLarge, "24000")]
        },
        new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "codex")
        {
            Skipped = true, Notes = [new TransferNote(TransferNoteKind.Shadowed, "main")]
        },
        new TransferChange(TransferKind.Servers, "feed", SyncChangeKind.Added, "main")
        {
            Skipped = true, Notes = [new TransferNote(TransferNoteKind.Unsupported)]
        },
        new TransferChange(TransferKind.Instructions, "", SyncChangeKind.Added, "main")
    ], "/home/user/.local/share/AgentsTray/sync-backups/20261216-120000-antigravity-work");
}
