using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Services.Agents.Codex;

/// <summary>
///     <c>codex … exec --json -</c>: an event a line. The launch's flags stand before <c>exec</c>, where Codex takes the
///     interactive ones too (<c>--search</c>, <c>--ask-for-approval</c>).
/// </summary>
internal sealed class CodexHeadless : IAgentHeadless
{
    /// <summary>The folder was chosen by the user or an agent of theirs; Codex would refuse one outside a repository.</summary>
    private const string AnyFolder = "--skip-git-repo-check";

    public IReadOnlyList<string> Arguments(IReadOnlyList<string> launch)
    {
        return [.. launch, "exec", "--json", AnyFolder, "-"];
    }

    public string Input(string prompt)
    {
        return prompt;
    }

    public HeadlessAnswer Read(string output)
    {
        string? session = null, text = null, error = null;
        foreach (var line in JsonLines.Read(output))
            switch (JsonLines.Text(line["type"]))
            {
                case "thread.started":
                    session = JsonLines.Text(line["thread_id"]);
                    break;
                case "item.completed" when JsonLines.Text(line["item"]?["type"]) == "agent_message":
                    text = JsonLines.Text(line["item"]?["text"]);
                    break;
                case "turn.failed":
                    error = JsonLines.Text(line["error"]?["message"]) ?? "The turn failed.";
                    break;
                case "error":
                    error = JsonLines.Text(line["message"]);
                    break;
                case "turn.completed":
                    // An error before it was one Codex went on from (a lost connection made again).
                    error = null;
                    break;
            }

        return error is null ? new HeadlessAnswer(session, text, null) : new HeadlessAnswer(session, null, error);
    }
}
