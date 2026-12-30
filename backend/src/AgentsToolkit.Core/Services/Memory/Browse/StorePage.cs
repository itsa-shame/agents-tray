using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>A page as the store answers it (<c>/api/v1/…/pages/&lt;path&gt;</c>).</summary>
/// <param name="VersionId">The id of its present version.</param>
/// <param name="Created">When its first version was written.</param>
/// <param name="Updated">When its present version was written.</param>
/// <param name="Agent">The store's name of the agent whose session the page sums up (<c>claude-code</c>).</param>
/// <param name="SessionId">That session.</param>
/// <param name="Metadata">What the page carries besides its text: its frontmatter, and whether it is pinned.</param>
/// <param name="Author">The store's user who wrote the present version; null for the store's own token.</param>
public sealed record StorePage(
    StorePath Place,
    string VersionId,
    string Title,
    string Kind,
    DateTimeOffset Created,
    DateTimeOffset Updated,
    string Body,
    string? Agent,
    string? SessionId,
    string? Author,
    JsonObject Metadata);
