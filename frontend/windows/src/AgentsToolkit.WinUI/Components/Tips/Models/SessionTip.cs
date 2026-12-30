using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Tips.Models;

/// <summary>
///     A session row's tooltip, in sections: the full title; agent · subscription (· state); the context (bar,
///     percentage and tokens, or that there is no data); the prompts (finished sessions); labelled facts (model, when
///     it started or was last active); the folder. The view gives it a fixed width and cuts what does not fit.
/// </summary>
public sealed record SessionTip(
    string Title,
    string Subtitle,
    string ContextLabel,
    bool HasContext,
    double ContextPercent,
    string ContextText,
    bool ContextWarn,
    string PromptsLabel,
    ValueList<string> Prompts,
    ValueList<TipFact> Facts,
    string Folder)
{
    public static readonly SessionTip Empty = new("", "", "", false, 0, "", false, "", ValueList<string>.Empty,
        ValueList<TipFact>.Empty, "");

    public bool HasPrompts => Prompts.Count > 0;
}