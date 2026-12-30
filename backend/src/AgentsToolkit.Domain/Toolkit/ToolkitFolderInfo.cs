namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A connected subscription's folder in the toolkit.</summary>
/// <param name="Folder">Its id in the toolkit: the machine (<c>local</c> for this computer) and the subscription, as <c>local/work</c>.</param>
/// <param name="MachineId">The server it is on; null for this computer.</param>
/// <param name="AccountId">The subscription.</param>
public sealed record ToolkitFolderInfo(string Folder, string? MachineId, string AccountId)
{
    /// <summary>Why the last pass left it out (it could not be read or reached); null when it took part.</summary>
    public string? Unread { get; init; }

    /// <summary>How many entries it could not write at the last pass; they are tried again at the next one.</summary>
    public int Failed { get; init; }
}
