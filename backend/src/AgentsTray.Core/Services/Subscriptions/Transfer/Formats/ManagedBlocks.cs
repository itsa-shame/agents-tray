using AgentsTray.Core.Services.Launch.Run;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>The blocks the tray keeps in an agent's instructions besides Codex's copied rules.</summary>
public static class ManagedBlocks
{
    /// <summary>What an agent on a server is told about system packages (<see cref="ServerAgentNotes" />).</summary>
    public static readonly MarkedBlock ServerNotes = new(ServerAgentNotes.Begin, ServerAgentNotes.End);
}
