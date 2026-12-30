using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Abstractions;

/// <summary>
///     One kind of entries (skills, rules, MCP servers, the instructions) in an agent's folders, read into the form no
///     agent owns and written from it the agent's own way. An agent hands out one store per kind it has
///     (<c>IAgent.Portable</c>), so a transfer between two agents asks the stores and never the agents' kinds. A link
///     is never read or written through.
/// </summary>
public interface IPortableStore
{
    ToolkitKind Kind { get; }

    /// <summary>
    ///     The format of the native text this store reads and writes (<see cref="PortableItem.Native" />); null when an
    ///     entry has no text of its own beside its form (a skill's files, a part of Codex's rules block).
    /// </summary>
    string? NativeFormat { get; }

    /// <summary>The folder's entries, by name; none when it has not got any.</summary>
    /// <exception cref="IOException">The entries are there but cannot be read (a file that is not JSON), or are too many.</exception>
    IReadOnlyList<PortableItem> Read(string home);

    /// <summary>
    ///     What the agent will not honour of each item were they all written into the folder, in the items' order
    ///     (<see cref="ToolkitNoteKind.Unsupported" /> and <see cref="ToolkitNoteKind.Protected" />: the item is not
    ///     written at all).
    /// </summary>
    IReadOnlyList<IReadOnlyList<ToolkitNote>> Notes(string home, IReadOnlyList<PortableItem> items);

    /// <summary>Whether the folder has an entry of that name.</summary>
    bool Has(string home, string name);

    /// <summary>Whether the folder's entry of the item's name is what <see cref="Write" /> would leave there.</summary>
    bool Holds(string home, PortableItem item);

    /// <summary>Copies the folder's entry of that name into the backup folder, before it is replaced.</summary>
    void BackUp(string home, string name, string backupFolder);

    /// <summary>Puts the item in, in place of the entry of its name; every other entry stays.</summary>
    void Write(string home, PortableItem item);

    /// <summary>Takes the entry of that name out; every other entry stays. Nothing happens when there is none.</summary>
    void Remove(string home, string name);

    /// <summary>
    ///     The folders and files whose changes may change the entries in the folder (a folder's every file below it),
    ///     for a watch; they need not be there.
    /// </summary>
    IReadOnlyList<string> Watched(string home);
}
