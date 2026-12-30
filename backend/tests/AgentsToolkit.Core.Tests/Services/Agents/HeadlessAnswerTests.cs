using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Agents;

/// <summary>The agents' own output of print mode (Claude Code 2.1.358, Codex 0.178.0, Antigravity CLI 1.6.5), shortened.</summary>
public sealed class HeadlessAnswerTests
{
    [Theory]
    [InlineData(AgentKind.Claude, """{"session_id":"s1","is_error":false,"subtype":"success","result":"PONG","type":"result"}""")]
    [InlineData(AgentKind.Codex, "{\"type\":\"thread.started\",\"thread_id\":\"s1\"}\n2026 WARN x\n{\"type\":\"error\",\"message\":\"reconnecting\"}\n{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"looking\"}}\n{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"PONG\"}}\n{\"type\":\"turn.completed\"}")]
    [InlineData(AgentKind.Antigravity, "{\"event\":\"init\",\"conversation_id\":\"s1\"}\n{\"event\":\"result\",\"result\":{\"conversation_id\":\"s1\",\"status\":\"SUCCESS\",\"response\":\"PONG\\n\"}}")]
    public void The_final_answer_and_the_session_are_read(AgentKind agent, string output)
    {
        Assert.Equal(new HeadlessAnswer("s1", "PONG", null), Read(agent, output));
    }

    [Theory]
    [InlineData(AgentKind.Claude, """{"session_id":"s1","is_error":true,"result":"Not logged in","type":"result"}""", "Not logged in")]
    [InlineData(AgentKind.Codex, "{\"type\":\"thread.started\",\"thread_id\":\"s1\"}\n{\"type\":\"turn.failed\",\"error\":{\"message\":\"limit\"}}", "limit")]
    [InlineData(AgentKind.Antigravity, "{\"event\":\"result\",\"result\":{\"conversation_id\":\"s1\",\"status\":\"ERROR\",\"error\":\"quota\"}}", "quota")]
    public void A_failure_keeps_its_reason(AgentKind agent, string output, string error)
    {
        Assert.Equal(new HeadlessAnswer("s1", null, error), Read(agent, output));
    }

    [Theory]
    [InlineData(AgentKind.Claude)]
    [InlineData(AgentKind.Codex)]
    [InlineData(AgentKind.Antigravity)]
    public void No_output_is_no_answer(AgentKind agent)
    {
        Assert.Equal(new HeadlessAnswer(null, null, null), Read(agent, "npm warn\n{broken"));
    }

    [Fact]
    public void Codex_takes_the_launch_s_flags_before_exec()
    {
        Assert.Equal(["--search", "exec", "--json", "--skip-git-repo-check", "-"],
            AgentsService.Default().Find(AgentKind.Codex).Headless.Arguments(["--search"]));
    }

    private static HeadlessAnswer Read(AgentKind agent, string output)
    {
        return AgentsService.Default().Find(agent).Headless.Read(output);
    }
}
