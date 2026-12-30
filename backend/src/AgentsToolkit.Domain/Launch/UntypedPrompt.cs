using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     A prompt that did not get into the input of the session opened for it (<c>launch.promptNotTyped</c>): the clients
///     offer it to the user to copy.
/// </summary>
/// <param name="Outcome">
///     Why: <see cref="PromptOutcome.NotTyped" />, <see cref="PromptOutcome.NotOpened" /> or
///     <see cref="PromptOutcome.Unsupported" />.
/// </param>
/// <param name="Prompt">The whole prompt, also when the input was to name its file.</param>
public sealed record UntypedPrompt(
    AgentKind Agent,
    string AccountId,
    string Folder,
    PromptOutcome Outcome,
    string Prompt)
{
    /// <summary>The machine of the session; null = this computer.</summary>
    public string? MachineId { get; init; }
}
