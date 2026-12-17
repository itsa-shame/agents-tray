using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>
///     A subagent kept as Markdown with frontmatter: <c>name</c> and <c>description</c> are needed, every other key is
///     the agent's own setting (<see cref="PortableAgent.Extras" />), the text after it is the agent's instructions.
///     Claude Code reads <c>agents/**/*.md</c> (<paramref name="recursive" />); Antigravity reads
///     <c>config/agents/&lt;name&gt;.md</c> and <c>config/agents/&lt;name&gt;/agent.md</c> (<paramref name="folderFile" />).
/// </summary>
/// <param name="name">Names the format in <see cref="PortableItem.Native" />.</param>
/// <param name="recursive">Whether files in subfolders are agents too.</param>
/// <param name="folderFile">The file an agent of its own folder is kept in; null when the agent has no such layout.</param>
public sealed class MarkdownAgentFormat(string name, bool recursive, string? folderFile) : IAgentFileFormat
{
    public string Name => name;

    public string Extension => ".md";

    private const string NameKey = "name";
    private const string DescriptionKey = "description";

    public IEnumerable<FileInfo> Files(DirectoryInfo root)
    {
        var files = root.EnumerateFiles("*" + Extension).Where(file => file.LinkTarget is null);
        var folders = root.EnumerateDirectories().Where(folder => folder.LinkTarget is null && !folder.Name.StartsWith('.'));
        if (recursive) return files.Concat(folders.SelectMany(Files));

        return folderFile is null
            ? files
            : files.Concat(folders.Select(folder => new FileInfo(Path.Combine(folder.FullName, folderFile)))
                .Where(file => file is { Exists: true, LinkTarget: null }));
    }

    public PortableAgent? Parse(string text)
    {
        var front = Frontmatter.Parse(text);
        var agentName = front.Text(NameKey)?.Trim();
        var description = front.Text(DescriptionKey)?.Trim();
        if (string.IsNullOrEmpty(agentName) || string.IsNullOrEmpty(description)) return null;

        return new PortableAgent(agentName, description, front.Body)
        {
            Extras = front.Keys.Where(key => key is not (NameKey or DescriptionKey)).Distinct(StringComparer.Ordinal).ToList()
        };
    }

    public string Compose(PortableAgent agent, string? over)
    {
        IReadOnlyList<FrontmatterField> fields =
        [
            FrontmatterField.Scalar(NameKey, agent.Name),
            FrontmatterField.Scalar(DescriptionKey, agent.Description)
        ];
        return over is null ? Frontmatter.Compose(fields, agent.Instructions) : Frontmatter.Rewrite(over, fields, agent.Instructions);
    }
}
