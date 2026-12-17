using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Toolkit.Models;

/// <summary>An entry as a connected folder holds it now.</summary>
/// <param name="Item">The entry read through its agent's store, with its own text where the store keeps one.</param>
/// <param name="NativeHash">Of the entry as written there: any edit changes it.</param>
/// <param name="NeutralHash">Of what any agent would take of it: the same for the copies of one entry in two kinds.</param>
public sealed record FolderEntry(PortableItem Item, string NativeHash, string NeutralHash);
