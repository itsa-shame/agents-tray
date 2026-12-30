namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>A version of a page as the store lists it.</summary>
/// <param name="Author">The store's user who wrote it; null for the store's own token.</param>
public sealed record StoreVersion(string Id, DateTimeOffset Time, int Characters, string? Author);
