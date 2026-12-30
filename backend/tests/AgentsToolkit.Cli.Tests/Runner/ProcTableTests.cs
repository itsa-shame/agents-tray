using AgentsToolkit.Cli.Runner.Unix;

namespace AgentsToolkit.Cli.Tests.Runner;

/// <summary>Linux's process table read from /proc (a scratch copy of its shape), with no ps.</summary>
public sealed class ProcTableTests : IDisposable
{
    private readonly TempDir _proc = new();

    public void Dispose()
    {
        _proc.Dispose();
    }

    [Theory]
    [InlineData("501 (claude) S 500 500 500 34816 501 4194560 0 0", 501, 500, 500, "claude")]
    [InlineData("777 (tmux: server) S 1 777 777 0 -1 4194624", 777, 1, 777, "tmux: server")]
    [InlineData("42 (a) b) (c) R 41 40 40 0", 42, 41, 40, "a) b) (c")]
    public void A_stat_line_reads_as_a_row_whatever_its_command_holds(string stat, int pid, int parent, int group,
        string command)
    {
        Assert.Equal(new ProcessRow(pid, parent, group, command), ProcTable.Parse(stat));
    }

    [Theory]
    [InlineData("")]
    [InlineData("501 claude S 500 500")]
    [InlineData("x (claude) S 500 500")]
    [InlineData("501 (claude) S")]
    public void A_line_of_another_shape_is_no_row(string stat)
    {
        Assert.Null(ProcTable.Parse(stat));
    }

    [Fact]
    public void Every_numbered_folder_with_a_stat_is_a_process_and_the_rest_is_skipped()
    {
        Write("1/stat", "1 (init) S 0 1 1 0");
        Write("500/stat", "500 (agents-toolkit-cli) S 1 500 500 34816");
        Write("self/stat", "500 (agents-toolkit-cli) S 1 500 500 34816");
        Write("sys/kernel", "");
        Directory.CreateDirectory(_proc.Combine("600")); // ended between the listing and the read

        var rows = ProcTable.Read(_proc.Path).OrderBy(row => row.Pid);

        Assert.Equal([new ProcessRow(1, 0, 1, "init"), new ProcessRow(500, 1, 500, "agents-toolkit-cli")], rows);
        Assert.True(ProcTable.IsHere(_proc.Path));
        Assert.False(ProcTable.IsHere(_proc.Combine("sys")));
    }

    [Fact]
    public void A_process_s_terminal_is_where_its_stdin_points()
    {
        if (!OperatingSystem.IsLinux()) return; // the link is made as the kernel shows it

        Directory.CreateDirectory(_proc.Combine("500", "fd"));
        File.CreateSymbolicLink(_proc.Combine("500", "fd", "0"), "/dev/pts/3");
        Directory.CreateDirectory(_proc.Combine("600", "fd"));
        File.CreateSymbolicLink(_proc.Combine("600", "fd", "0"), "/dev/null");

        Assert.Equal("/dev/pts/3", ProcTable.TtyOf(500, _proc.Path));
        Assert.Null(ProcTable.TtyOf(600, _proc.Path));
        Assert.Null(ProcTable.TtyOf(700, _proc.Path));
    }

    private void Write(string relative, string content)
    {
        var path = _proc.Combine(relative.Split('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
