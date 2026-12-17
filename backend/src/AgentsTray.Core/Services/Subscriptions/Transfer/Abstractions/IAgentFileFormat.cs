using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;

/// <summary>How an agent keeps its subagents, a file each: where the files are, and what one says.</summary>
public interface IAgentFileFormat
{
    /// <summary>Names the format in <see cref="PortableItem.Native" />.</summary>
    string Name { get; }

    /// <summary>The extension of the file written for an agent the folder does not have yet.</summary>
    string Extension { get; }

    /// <summary>The files under the agents' folder that the agent reads (none behind a link).</summary>
    IEnumerable<FileInfo> Files(DirectoryInfo root);

    /// <summary>The agent a file holds; null when the file lacks what the agent needs of one (its name, its description).</summary>
    /// <exception cref="FormatException">The file is not in the format.</exception>
    PortableAgent? Parse(string text);

    /// <summary>
    ///     The file's text for an agent that came from another format: written over <paramref name="over" />, the text of
    ///     the folder's own file of that agent, keeping its other settings; a new file when there is none.
    /// </summary>
    string Compose(PortableAgent agent, string? over);
}
