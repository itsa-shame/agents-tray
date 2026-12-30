using AgentsToolkit.Core.Services.Memory.Connection;

namespace AgentsToolkit.Core.Tests.Services.Memory.Connection;

public sealed class ShellLinesTests
{
    private static readonly string[] Arguments = ["--data-dir", "/data dir/it's", "hook"];

    [Fact]
    public void Sh_gets_every_word_in_single_quotes()
    {
        Assert.Equal(@"'/opt/ai memory' '--data-dir' '/data dir/it'\''s' 'hook'",
            ShellLines.Posix("/opt/ai memory", Arguments));
    }

    [Fact]
    public void PowerShell_gets_the_call_operator_and_quotes_only_what_needs_them()
    {
        Assert.Equal(@"& 'C:\memory\ai-memory.exe' --data-dir 'C:\data dir\it''s' hook",
            ShellLines.PowerShell(@"C:\memory\ai-memory.exe", ["--data-dir", @"C:\data dir\it's", "hook"]));
    }

    [Fact]
    public void Cmd_gets_plain_words_and_a_call_with_quotes_only_when_a_word_has_a_space()
    {
        Assert.Equal(@"C:\memory\ai-memory.exe --data-dir C:\data hook",
            ShellLines.Cmd(@"C:\memory\ai-memory.exe", ["--data-dir", @"C:\data", "hook"]));
        Assert.Equal("call \"C:\\my memory\\ai-memory.exe\" --data-dir \"C:\\my memory\\data\" hook",
            ShellLines.Cmd(@"C:\my memory\ai-memory.exe", ["--data-dir", @"C:\my memory\data", "hook"]));
    }
}
