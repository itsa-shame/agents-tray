namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A connected folder a change came from, with its names when the change was recorded.</summary>
/// <param name="Id">The folder's id: <c>local/&lt;subscription&gt;</c> or <c>&lt;server&gt;/&lt;subscription&gt;</c>.</param>
/// <param name="Subscription">The subscription's name then.</param>
public sealed record ToolkitHistoryFolder(string Id, string Subscription)
{
    /// <summary>The server's name then; null for this computer.</summary>
    public string? Machine { get; init; }
}
