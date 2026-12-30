using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     <c>agy -p</c>. It takes a prompt from its standard input as a JSON message only, and answers an event a line then
///     (1.6.5).
/// </summary>
internal sealed class AgyHeadless : IAgentHeadless
{
    public IReadOnlyList<string> Arguments(IReadOnlyList<string> launch)
    {
        // The empty prompt joined to its flag: a separate argument after -p would be taken for the prompt.
        return [.. launch, "--input-format", "stream-json", "--output-format", "stream-json", "-p="];
    }

    public string Input(string prompt)
    {
        return new JsonObject { ["event"] = "user", ["message"] = new JsonObject { ["content"] = prompt } }
            .ToJsonString() + "\n";
    }

    public HeadlessAnswer Read(string output)
    {
        var lines = JsonLines.Read(output);
        var result = lines.LastOrDefault(line => JsonLines.Text(line["event"]) == "result")?["result"];
        var session = JsonLines.Text(result?["conversation_id"]) ??
                      lines.Select(line => JsonLines.Text(line["conversation_id"])).FirstOrDefault(id => id is not null);
        return JsonLines.Text(result?["status"]) == "SUCCESS"
            ? new HeadlessAnswer(session, JsonLines.Text(result?["response"])?.TrimEnd(), null)
            : new HeadlessAnswer(session, null, JsonLines.Text(result?["error"]));
    }
}
