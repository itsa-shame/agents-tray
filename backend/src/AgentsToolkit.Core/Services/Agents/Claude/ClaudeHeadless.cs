using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary><c>claude -p</c>: what would ask for a permission is refused, and one JSON object tells the result.</summary>
internal sealed class ClaudeHeadless : IAgentHeadless
{
    public IReadOnlyList<string> Arguments(IReadOnlyList<string> launch)
    {
        return [.. launch, "--print", "--output-format", "json"];
    }

    public string Input(string prompt)
    {
        return prompt;
    }

    public HeadlessAnswer Read(string output)
    {
        var result = JsonLines.Read(output).LastOrDefault(line => JsonLines.Text(line["type"]) == "result");
        var session = JsonLines.Text(result?["session_id"]);
        var text = JsonLines.Text(result?["result"]);
        var failed = result?["is_error"]?.GetValueKind() == System.Text.Json.JsonValueKind.True;
        return failed || text is null
            ? new HeadlessAnswer(session, null, text ?? JsonLines.Text(result?["subtype"]))
            : new HeadlessAnswer(session, text, null);
    }
}
