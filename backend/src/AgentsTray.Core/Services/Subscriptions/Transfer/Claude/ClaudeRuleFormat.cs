using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Claude;

/// <summary>
///     A Claude Code rule file (<c>rules/**/*.md</c>): for every file, or with <c>paths</c> in its frontmatter for the
///     files that match. It has no rule loaded on demand: one from Antigravity is loaded always, which the notes say.
/// </summary>
public sealed class ClaudeRuleFormat : IRuleFileFormat
{
    public string Name => "claude-rule";

    public bool Recursive => true;

    private const string PathsKey = "paths";

    public PortableRule Parse(string name, string text)
    {
        var parsed = Frontmatter.Parse(text);
        return new PortableRule(name, parsed.Body, parsed.Values(PathsKey));
    }

    public string Compose(PortableRule rule)
    {
        return rule.Globs.Count > 0
            ? Frontmatter.Compose([FrontmatterField.List(PathsKey, rule.Globs)], rule.Body)
            : rule.Body;
    }

    public IReadOnlyList<TransferNote> Notes(PortableRule rule, string text)
    {
        return rule.OnDemand ? [new TransferNote(TransferNoteKind.ScopeLost)] : [];
    }
}
