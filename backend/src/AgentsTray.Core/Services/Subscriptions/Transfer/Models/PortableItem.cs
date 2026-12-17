namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>
///     One entry of an agent's folder read into a form no agent owns: a skill, a rule, an MCP server, the instructions.
///     Another agent's store writes it its own way.
/// </summary>
/// <param name="Name">Names the entry inside its kind; empty for the instructions, of which a folder has one.</param>
public abstract record PortableItem(string Name)
{
    /// <summary>
    ///     The entry as its own agent keeps it, by that agent's format: a store that reads its own format back writes
    ///     this, so a copy between two folders of one agent loses nothing. Null when the item was not read from a folder.
    /// </summary>
    public PortableNative? Native { get; init; }

    /// <summary>The native text when it is in <paramref name="format" />; null otherwise.</summary>
    public string? NativeIn(string format)
    {
        return Native is { } native && native.Format == format ? native.Text : null;
    }
}
