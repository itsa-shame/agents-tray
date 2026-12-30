using System.IO.Pipelines;
using System.Text;
using AgentsToolkit.Cli.Bridge;
using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Cli.Tests.Bridge;

/// <summary>The lines between an agent and the store's bridge: carried as they are, and a written page recorded.</summary>
public sealed class BridgePipeTests
{
    private const string Ask = """{"id":1,"method":"tools/call","params":{"name":"memory_write_page","arguments":{"body":"Порты"}}}""";
    private const string Answer = """{"id":1,"result":{"content":[{"type":"text","text":"{\"page_id\":\"v1\"}"}]}}""";

    [Fact]
    public async Task Both_ways_carry_every_byte_and_the_write_is_recorded_before_the_agent_hears_of_it()
    {
        using var temp = new TempDir();
        var journal = new MemoryWriteJournal(temp.Combine("memory"));
        var recorder = new MemoryWriteRecorder(journal, AgentKind.Claude, "work", "s1", new ListLogger());
        Pipe agentSays = new(), agentHears = new(), bridgeHears = new(), bridgeSays = new();

        var run = BridgePipe.RunAsync(agentSays.Reader.AsStream(), agentHears.Writer.AsStream(),
            bridgeHears.Writer.AsStream(), bridgeSays.Reader.AsStream(), recorder, new ListLogger());
        using var bridgeInput = new StreamReader(bridgeHears.Reader.AsStream());
        using var agentInput = new StreamReader(agentHears.Reader.AsStream());

        await agentSays.Writer.WriteAsync(Encoding.UTF8.GetBytes(Ask + "\n"));
        Assert.Equal(Ask, await bridgeInput.ReadLineAsync());
        // In two parts, as a long answer comes.
        await bridgeSays.Writer.WriteAsync(Encoding.UTF8.GetBytes(Answer[..20]));
        await bridgeSays.Writer.WriteAsync(Encoding.UTF8.GetBytes(Answer[20..] + "\n"));
        Assert.Equal(Answer, await agentInput.ReadLineAsync());
        Assert.Equal(new MemoryWrite("v1", AgentKind.Claude, "work", "s1"), Assert.Single(journal.Read()).Value);

        // The agent ends: so does the bridge's input, then the bridge and the command.
        await agentSays.Writer.CompleteAsync();
        Assert.Null(await bridgeInput.ReadLineAsync());
        await bridgeSays.Writer.CompleteAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void The_present_version_answered_for_an_equal_text_stays_its_writer_s()
    {
        using var temp = new TempDir();
        var journal = new MemoryWriteJournal(temp.Combine("memory"));
        var recorder = new MemoryWriteRecorder(journal, AgentKind.Claude, "work", null, new ListLogger());
        var made = Guid.CreateVersion7();
        var older = Guid.CreateVersion7(DateTimeOffset.UtcNow.AddHours(-1));

        foreach (var version in new[] { made, older })
        {
            recorder.Asked(Ask);
            recorder.Answered(Answer.Replace("v1", version.ToString(), StringComparison.Ordinal));
        }

        Assert.Equal([made.ToString()], journal.Read().Keys);
    }

    [Fact]
    public async Task A_record_that_cannot_be_written_is_logged_and_the_agent_still_gets_its_answer()
    {
        using var temp = new TempDir();
        File.WriteAllText(temp.Combine("taken"), "a file where the folder should be");
        var log = new ListLogger();
        var recorder = new MemoryWriteRecorder(new MemoryWriteJournal(temp.Combine("taken")), AgentKind.Codex, null, null,
            log);
        recorder.Asked(Ask);
        using var output = new MemoryStream();

        await BridgePipe.RunAsync(new MemoryStream(), output, new MemoryStream(),
            new MemoryStream(Encoding.UTF8.GetBytes(Answer)), recorder, log);

        Assert.Equal(Answer, Encoding.UTF8.GetString(output.ToArray()));
        Assert.Contains(log.Lines, line => line.Text.Contains("was not recorded", StringComparison.Ordinal));
    }
}
