namespace AgentsToolkit.Core.Services.Agents.Models;

/// <summary>
///     How the agent's input shows a pasted prompt (docs/open-session/PLAN.md, spike results). An agent folds a long paste
///     into a placeholder, which the user cannot read before sending.
/// </summary>
/// <param name="SecondPasteUnfolds">The same paste once more shows a folded one in full.</param>
/// <param name="MaxCharacters">The longest paste it shows; null = any.</param>
/// <param name="MaxLines">The most lines it shows; null = any.</param>
public sealed record PromptInput(bool SecondPasteUnfolds, int? MaxCharacters = null, int? MaxLines = null)
{
    /// <summary>Whether the input ends up showing the whole prompt.</summary>
    public bool Shows(string prompt)
    {
        return SecondPasteUnfolds ||
               (prompt.Length <= (MaxCharacters ?? int.MaxValue) &&
                prompt.AsSpan().Count('\n') < (MaxLines ?? int.MaxValue));
    }
}
