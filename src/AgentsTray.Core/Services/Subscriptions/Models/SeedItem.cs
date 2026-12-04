namespace AgentsTray.Core.Services.Subscriptions.Models;

/// <summary>
///     Something a new subscription's folder can start with, copied from the agent's own folder: a file or
///     a folder at <paramref name="RelativePath" />, without the child named <paramref name="SkipChild" />.
/// </summary>
/// <param name="Key">Names the item for the texts and the form.</param>
public sealed record SeedItem(string Key, string RelativePath, bool IsFolder, string? SkipChild = null);