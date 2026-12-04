using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Sessions.Processes;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Tests.Sessions;

public class ProcessInspectionTests
{
    private const string ThreadId = "019a8f3c-1d2e-7a10-9b3c-0123456789ab";

    [Theory]
    [InlineData(new string[0], true)]
    [InlineData(new[] { "fix the tests" }, true)]
    [InlineData(new[] { "-m", "gpt-5", "resume", ThreadId }, true)]
    [InlineData(new[] { "-C", "app-server", "fork" }, true)]
    [InlineData(new[] { "app-server" }, false)]
    [InlineData(new[] { "-c", "x=1", "exec", "do it" }, false)]
    [InlineData(new[] { "mcp-server" }, false)]
    [InlineData(new[] { "--version" }, false)]
    public void Codex_tells_its_tui_from_its_background_commands(string[] arguments, bool interactive)
    {
        Assert.Equal(interactive, AgentProcessFilter.IsInteractive(AgentKind.Codex, arguments));
    }

    [Theory]
    [InlineData(new string[0], true)]
    [InlineData(new[] { "-c" }, true)]
    [InlineData(new[] { "--conversation", ThreadId }, true)]
    [InlineData(new[] { "--bg-updater", "--app_data_dir=antigravity-cli", "--gemini_dir=.gemini" }, false)]
    [InlineData(new[] { "--hub", "--hub-port=4100", "--app_data_dir=antigravity" }, false)]
    [InlineData(new[] { "acp" }, false)]
    [InlineData(new[] { "remote-control", "start" }, false)]
    [InlineData(new[] { "-p", "/usage", "--output-format", "json" }, false)]
    public void Antigravity_tells_its_tui_from_updater_hub_and_print_mode(string[] arguments, bool interactive)
    {
        Assert.Equal(interactive, AgentProcessFilter.IsInteractive(AgentKind.Antigravity, arguments));
    }

    [Fact]
    public void Unknown_arguments_count_as_a_session_and_resume_ids_come_from_the_command_line()
    {
        Assert.True(AgentProcessFilter.IsInteractive(AgentKind.Codex, null));
        Assert.Equal(ThreadId,
            AgentProcessFilter.ResumedSessionId(AgentKind.Codex, ["-m", "gpt-5", "resume", ThreadId]));
        Assert.Null(AgentProcessFilter.ResumedSessionId(AgentKind.Codex, ["resume", "--last"]));
        Assert.Null(AgentProcessFilter.ResumedSessionId(AgentKind.Codex, ["resume", "my-thread-name"]));
        Assert.Equal(ThreadId,
            AgentProcessFilter.ResumedSessionId(AgentKind.Antigravity, ["--conversation", ThreadId]));
        Assert.Equal(ThreadId,
            AgentProcessFilter.ResumedSessionId(AgentKind.Antigravity, [$"--conversation={ThreadId}"]));
        Assert.Equal(["agy", "antigravity"], AgentProcessFilter.ProcessNames(AgentKind.Antigravity));
    }

    [Theory]
    [InlineData(@"""C:\Program Files\x\codex.exe"" resume abc",
        new[] { @"C:\Program Files\x\codex.exe", "resume", "abc" })]
    [InlineData(@"codex.exe ""fix the \""login\"" test"" -m gpt",
        new[] { "codex.exe", @"fix the ""login"" test", "-m", "gpt" })]
    [InlineData(@"agy.exe C:\a\b\ ""D:\x y\\""", new[] { "agy.exe", @"C:\a\b\", @"D:\x y\" })]
    [InlineData(@"C:\tools\codex.exe   """, new[] { @"C:\tools\codex.exe", "" })]
    public void Windows_command_lines_split_like_the_c_runtime(string commandLine, string[] expected)
    {
        Assert.Equal(expected, WindowsCommandLine.Split(commandLine));
    }

    [Fact]
    public void Linux_stat_parent_is_read_after_the_name_even_with_spaces_and_parentheses()
    {
        Assert.Equal(1200, LinuxProcessInspector.ParseParent("1234 (node (gemini) x) S 1200 1234 1234 0 -1"));
        Assert.Null(LinuxProcessInspector.ParseParent("garbage"));
    }

    [Fact]
    public void Linux_reads_arguments_from_a_proc_tree()
    {
        using var proc = new TempDir();
        proc.Write(Path.Combine("42", "cmdline"), "/usr/local/bin/codex\0resume\0" + ThreadId + "\0");
        proc.Write(Path.Combine("42", "stat"), "42 (codex) S 7 42 42 0");
        var inspector = new LinuxProcessInspector(proc.Path);

        Assert.Equal(["resume", ThreadId], inspector.Arguments(42));
        Assert.Equal(7, inspector.ParentId(42));
        Assert.Null(inspector.Arguments(43));
    }

    [Fact]
    public void Mac_procargs_skip_the_executable_path_and_padding()
    {
        var data = new List<byte>(BitConverter.GetBytes(3));
        data.AddRange(Encoding.UTF8.GetBytes("/opt/homebrew/bin/codex\0\0\0\0codex\0resume\0" + ThreadId +
                                             "\0PATH=/usr/bin\0"));

        Assert.Equal(["resume", ThreadId], MacProcessInspector.ParseProcArgs(data.ToArray()));
        Assert.Null(MacProcessInspector.ParseProcArgs([1, 2]));
    }

    [Fact]
    public void The_agent_is_the_first_ancestor_with_its_name_past_the_shell()
    {
        var table = new Dictionary<int, (int? Parent, string? Name)>
        {
            [500] = (400, "agents-tray-cli"),
            [400] = (300, "cmd"),
            [300] = (200, "agy.exe"),
            [200] = (1, "WindowsTerminal")
        };

        (int? Parent, string? Name) Lookup(int pid)
        {
            return table.TryGetValue(pid, out var entry) ? entry : (null, null);
        }

        Assert.Equal(300, ProcessAncestry.FindAgent(500, Lookup, ["agy", "antigravity"]));
        Assert.Null(ProcessAncestry.FindAgent(500, Lookup, ["codex"]));
        Assert.Null(ProcessAncestry.FindAgent(999, Lookup, ["agy"]));
    }

    [Fact]
    public void Trailing_separators_of_a_current_directory_are_dropped_except_at_a_root()
    {
        Assert.Equal(@"D:\Projects\site", SystemProcessLister.Normalize(@"D:\Projects\site\"));
        Assert.Equal(@"D:\", SystemProcessLister.Normalize(@"D:\"));
        Assert.Equal("/", SystemProcessLister.Normalize("/"));
        Assert.Null(SystemProcessLister.Normalize(""));
    }

    [Fact]
    public void Windows_reads_the_folder_arguments_and_parent_of_a_live_process()
    {
        if (!OperatingSystem.IsWindows()) return;

        var inspector = new WindowsProcessInspector();
        var pid = Environment.ProcessId;

        Assert.Equal(
            Environment.CurrentDirectory.TrimEnd('\\'),
            SystemProcessLister.Normalize(inspector.WorkingDirectory(pid)),
            StringComparer.OrdinalIgnoreCase);
        Assert.NotNull(inspector.Arguments(pid));
        Assert.True(inspector.ParentId(pid) > 0);
        Assert.Null(inspector.WorkingDirectory(int.MaxValue - 1));
    }

    [Fact]
    public void An_environment_block_gives_only_the_asked_variables()
    {
        const string block =
            "=C:=C:\\Users\0Path=C:\\bin\0codex_home=D:\\data\\codex\\work\0CODEX_HOME=second\0OTHER=1\0\0after=end";

        var windows = EnvironmentBlock.Parse(block, ["CODEX_HOME", "MISSING"], true);
        var unix = EnvironmentBlock.Parse(block, ["CODEX_HOME"], false);

        Assert.Equal(new Dictionary<string, string> { ["CODEX_HOME"] = @"D:\data\codex\work" }, windows);
        Assert.Equal(new Dictionary<string, string> { ["CODEX_HOME"] = "second" }, unix);
        Assert.Empty(EnvironmentBlock.Parse("", ["CODEX_HOME"], false));
    }

    [Fact]
    public void Linux_reads_the_environment_from_a_proc_tree()
    {
        using var proc = new TempDir();
        proc.Write(Path.Combine("42", "environ"),
            "PATH=/usr/bin\0CODEX_HOME=/home/user/.local/share/AgentsTray/codex/work\0");
        var inspector = new LinuxProcessInspector(proc.Path);

        Assert.Equal("/home/user/.local/share/AgentsTray/codex/work",
            inspector.Variables(42, ["CODEX_HOME"])!["CODEX_HOME"]);
        Assert.Empty(inspector.Variables(42, ["HOME"])!);
        Assert.Null(inspector.Variables(43, ["CODEX_HOME"]));
    }

    [Fact]
    public void Mac_procargs_carry_the_environment_after_the_arguments()
    {
        var data = new List<byte>(BitConverter.GetBytes(2));
        data.AddRange(Encoding.UTF8.GetBytes(
            "/opt/homebrew/bin/codex\0\0\0codex\0resume\0CODEX_HOME=/Users/user/data/codex/work\0PATH=/usr/bin\0\0executable_path=/x\0"));

        var environment =
            MacProcessInspector.ParseProcArgsEnvironment(data.ToArray(), ["CODEX_HOME", "executable_path"]);

        Assert.Equal(new Dictionary<string, string> { ["CODEX_HOME"] = "/Users/user/data/codex/work" }, environment);
        Assert.Null(MacProcessInspector.ParseProcArgsEnvironment([1, 2], ["CODEX_HOME"]));
    }

    [Fact]
    public void Windows_reads_the_environment_of_a_live_process()
    {
        if (!OperatingSystem.IsWindows()) return;

        var info = new ProcessStartInfo("ping.exe", ["-n", "30", "127.0.0.1"])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };
        info.Environment["AGENTS_TRAY_PROBE"] = @"D:\Projects\codex-home";
        using var child = Process.Start(info)!;
        try
        {
            var variables = new WindowsProcessInspector().Variables(child.Id, ["agents_tray_probe", "NOT_THERE"]);

            Assert.Equal(new Dictionary<string, string> { ["agents_tray_probe"] = @"D:\Projects\codex-home" },
                variables);
        }
        finally
        {
            child.Kill();
        }
    }

    [Theory]
    [InlineData(new[] { @"--gemini_dir=D:\agy\second" }, @"D:\agy\second")]
    [InlineData(new[] { "--conversation", ThreadId, "--gemini_dir", "/data/agy/second" }, "/data/agy/second")]
    [InlineData(new[] { "-gemini_dir=/data/agy/second" }, "/data/agy/second")]
    [InlineData(new[] { "--gemini_dir" }, null)]
    [InlineData(new string[0], null)]
    public void Antigravity_takes_its_folder_from_the_command_line(string[] arguments, string? expected)
    {
        Assert.Equal(expected, AgentProcessFilter.AgyGeminiDir(arguments));
    }

    [Fact]
    public void An_antigravity_folder_does_not_make_a_session_a_background_process()
    {
        Assert.True(AgentProcessFilter.IsInteractive(AgentKind.Antigravity, ["--gemini_dir=/data/agy/second"]));
        Assert.True(AgentProcessFilter.IsInteractive(AgentKind.Antigravity,
            ["--gemini_dir", "/data/agy/second", "--conversation", ThreadId]));
        Assert.False(AgentProcessFilter.IsInteractive(AgentKind.Antigravity,
            ["--gemini_dir=/data/agy/second", "--bg-updater"]));
        Assert.Equal(ThreadId,
            AgentProcessFilter.ResumedSessionId(AgentKind.Antigravity,
                ["--gemini_dir=/data/agy/second", "--conversation", ThreadId]));
    }
}