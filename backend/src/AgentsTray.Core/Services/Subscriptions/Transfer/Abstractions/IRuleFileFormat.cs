using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;

/// <summary>How an agent that keeps a rule per Markdown file writes one: what its frontmatter says about the files.</summary>
public interface IRuleFileFormat
{
    /// <summary>Names the format in <see cref="PortableItem.Native" />.</summary>
    string Name { get; }

    /// <summary>Whether rules are read from subfolders too.</summary>
    bool Recursive { get; }

    /// <summary>A rule file's text as a rule.</summary>
    PortableRule Parse(string name, string text);

    /// <summary>The file's text for a rule that came from another format.</summary>
    string Compose(PortableRule rule);

    /// <summary>What the agent will not honour of the rule, written as <paramref name="text" />.</summary>
    IReadOnlyList<TransferNote> Notes(PortableRule rule, string text);
}
