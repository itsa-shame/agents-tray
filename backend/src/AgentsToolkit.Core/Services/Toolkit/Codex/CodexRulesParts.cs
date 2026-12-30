using AgentsToolkit.Core.Services.Subscriptions.Sync;

namespace AgentsToolkit.Core.Services.Toolkit.Codex;

/// <summary>The rules block of a Codex <c>AGENTS.md</c> (<see cref="CodexRulesBlock" />): the shared toolkit's part of the file.</summary>
public sealed class CodexRulesParts : IFileParts
{
    public string Without(string text)
    {
        return CodexRulesBlock.Markers.Without(text);
    }

    public string With(string text, string? kept)
    {
        var result = Without(text);
        return kept is not null && CodexRulesBlock.Markers.Inner(kept) is { } inner
            ? CodexRulesBlock.Markers.With(result, inner)
            : result;
    }
}
