using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>One side of a transfer: a subscription's folder with its agent's stores.</summary>
/// <param name="Id">The subscription's id (a change names its source by it); empty for a folder that is not one yet.</param>
public sealed record TransferFolder(string Id, string Home, IReadOnlyList<IPortableStore> Stores);
