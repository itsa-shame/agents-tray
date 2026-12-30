using AgentsToolkit.Cli.Runner;
using AgentsToolkit.Cli.Runner.Unix;

namespace AgentsToolkit.Cli.Tests.Runner;

/// <summary>What ps lists, and which of it is a Unix runner's session.</summary>
public sealed class UnixSessionTests
{
    // Linux: runner 500 leads group 500 (the terminal's session): claude 501, its shell 502, a dev server 503 left by an
    // ended shell (now under init, still in the group), a tool 504 that started a session of its own below claude, its
    // child 505; the user's shell 400 (group 400) and an unrelated 600.
    private static readonly IReadOnlyList<ProcessRow> Linux =
    [
        new(400, 1, 400, "bash"), new(500, 400, 500, "agents-toolkit-cli"), new(501, 500, 500, "claude"),
        new(502, 501, 500, "bash"), new(503, 1, 500, "node"), new(504, 501, 504, "uv"), new(505, 504, 504, "python3"),
        new(600, 1, 600, "sshd")
    ];

    // macOS Terminal tab: login 1998 leads the group, the runner 2000 replaced its shell; claude 2006 and its shell 2010.
    private static readonly IReadOnlyList<ProcessRow> MacTab =
    [
        new(678, 1, 678, "/System/Applications/Utilities/Terminal.app/Contents/MacOS/Terminal"),
        new(1998, 678, 1998, "login"), new(2000, 1998, 1998, "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli"),
        new(2006, 2000, 1998, "/Users/user/.local/bin/claude"), new(2010, 2006, 1998, "/bin/zsh")
    ];

    [Fact]
    public void Ps_output_reads_as_rows_with_commands_and_noise_is_skipped()
    {
        var rows = ProcessTable.Parse(
            "    1     0     1 /sbin/launchd\n  500   400   500 /Users/user/Library/Application Support/x\n\nPID PPID\n 12 1\n");

        Assert.Equal([new ProcessRow(1, 0, 1, "/sbin/launchd"),
            new ProcessRow(500, 400, 500, "/Users/user/Library/Application Support/x")], rows);
    }

    [Fact]
    public void The_session_is_the_runner_s_group_and_everything_below_it()
    {
        Assert.Equal([500, 501, 502, 503, 504, 505], SessionProcesses.UnixMembers(Linux, 500).Order());
    }

    [Fact]
    public void An_agent_on_the_runner_s_pseudo_terminal_leads_a_group_of_the_session()
    {
        IReadOnlyList<ProcessRow> rows =
        [
            new(400, 1, 400, "bash"), new(500, 400, 500, "agents-toolkit-cli"), new(501, 500, 501, "claude"),
            new(503, 1, 501, "node"), new(600, 1, 600, "sshd")
        ];

        Assert.Equal([500, 501, 503], SessionProcesses.UnixMembers(rows, 500).Order());
    }

    [Fact]
    public void A_stop_ends_the_session_but_the_runner_and_never_the_user_s_shell()
    {
        var members = SessionProcesses.UnixMembers(Linux, 500);

        Assert.Equal([501, 502, 503, 504, 505], SessionProcesses.StopOrder(members, 501, 500, new HashSet<int>()));
    }

    [Fact]
    public void In_a_mac_tab_the_login_that_leads_the_group_is_never_part_of_the_session()
    {
        var members = SessionProcesses.UnixMembers(MacTab, 2000);

        Assert.Equal([2000, 2006, 2010], members.Order());
        Assert.Equal([2006, 2010], SessionProcesses.StopOrder(members, 2006, 2000, new HashSet<int>()));
    }

    [Fact]
    public void A_group_the_runner_or_its_login_leads_is_the_session_s_and_a_script_s_is_not()
    {
        IReadOnlyList<ProcessRow> script = [new(300, 1, 300, "bash"), new(310, 300, 300, "agents-toolkit-cli")];

        Assert.True(SessionProcesses.OwnsItsGroup(Linux, 500));
        Assert.True(SessionProcesses.OwnsItsGroup(MacTab, 2000));
        Assert.False(SessionProcesses.OwnsItsGroup(script, 310));
        Assert.False(SessionProcesses.OwnsItsGroup(Linux, 999));
    }
}
