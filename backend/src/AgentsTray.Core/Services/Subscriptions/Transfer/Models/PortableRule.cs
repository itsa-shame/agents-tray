namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>
///     A rule: a name, the text, and the files it is for (no globs: every file). Claude Code keeps it as
///     <c>rules/&lt;name&gt;.md</c> with <c>paths</c> in its frontmatter, Antigravity as
///     <c>config/rules/&lt;name&gt;.md</c> with a <c>trigger</c>, Codex as a part of its <c>AGENTS.md</c>.
/// </summary>
/// <param name="Name">The file's name without <c>.md</c>; a rule in a subfolder joins the parts with '-'.</param>
/// <param name="Body">The text without its frontmatter.</param>
public sealed record PortableRule(string Name, string Body, IReadOnlyList<string> Globs) : PortableItem(Name)
{
    /// <summary>
    ///     Antigravity loads it only when asked or when the model decides to (<c>manual</c>, <c>model_decision</c>);
    ///     the other agents have no such rule and would load it always.
    /// </summary>
    public bool OnDemand { get; init; }
}
