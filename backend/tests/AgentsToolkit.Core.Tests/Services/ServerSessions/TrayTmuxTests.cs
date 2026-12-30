using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.ServerSessions.Tmux;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSessions;

public sealed class TrayTmuxTests
{
    private static readonly TrayTmux Tmux = TrayTmux.For(new AppPaths("/home/agents-toolkit/.local/share/AgentsToolkit"));

    private const string Launch = "0123456789abcdef0123456789abcdef";

    [Fact]
    public void The_socket_and_the_configuration_live_in_the_data_folder_never_in_tmp_or_run_user()
    {
        Assert.Equal(Path.Combine("/home/agents-toolkit/.local/share/AgentsToolkit", "tmux", "sessions"), Tmux.Socket);
        Assert.Equal(Path.Combine("/home/agents-toolkit/.local/share/AgentsToolkit", "tmux", "tmux.conf"), Tmux.ConfigFile);
    }

    [Fact]
    public void A_new_session_runs_its_program_directly_in_its_folder_with_the_tray_s_configuration_and_utf8()
    {
        var spec = Tmux.NewSession(Launch, "/home/agents-toolkit/projects/site-0a1b2c3d", ["/cli", "run", "--cwd", "/x"]);

        Assert.Equal(TrayTmux.Program, spec.FileName);
        Assert.Equal(
            ["-u", "-S", Tmux.Socket, "-f", Tmux.ConfigFile, "new-session", "-s", Launch, "-c",
                "/home/agents-toolkit/projects/site-0a1b2c3d", "--", "/cli", "run", "--cwd", "/x"],
            spec.Arguments);
    }

    [Fact]
    public void A_detached_session_has_a_size_of_its_own()
    {
        Assert.Equal(
            ["-u", "-S", Tmux.Socket, "-f", Tmux.ConfigFile, "new-session", "-d", "-x", "160", "-y", "50", "-s", Launch,
                "-c", "/p", "--", "/cli"],
            Tmux.NewDetachedSession(Launch, "/p", ["/cli"]).Arguments);
    }

    [Fact]
    public void Attaching_and_asking_name_the_session_exactly()
    {
        Assert.Equal(["-u", "-S", Tmux.Socket, "attach-session", "-t", "=" + Launch], Tmux.Attach(Launch).Arguments);
        Assert.Equal(["-S", Tmux.Socket, "has-session", "-t", "=" + Launch], Tmux.HasSession(Launch).Arguments);
        Assert.Equal(["-S", Tmux.Socket, "list-sessions"], Tmux.ListSessions().Arguments);
        Assert.Equal(["-S", Tmux.Socket, "source-file", Tmux.ConfigFile], Tmux.Reload().Arguments);
    }

    [Fact]
    public void A_terminal_that_draws_styled_underlines_gets_them_as_its_client_s_feature()
    {
        var created = Tmux.NewSession(Launch, "/home/agents-toolkit/projects/site-0a1b2c3d", ["/cli"], true);
        var attached = Tmux.Attach(Launch, true);

        Assert.Equal(
            ["-T", "usstyle", "-u", "-S", Tmux.Socket, "-f", Tmux.ConfigFile, "new-session", "-s", Launch, "-c",
                "/home/agents-toolkit/projects/site-0a1b2c3d", "--", "/cli"],
            created.Arguments);
        Assert.Equal(["-T", "usstyle", "-u", "-S", Tmux.Socket, "attach-session", "-t", "=" + Launch], attached.Arguments);
    }

    [Fact]
    public void A_scope_of_the_user_s_manager_wraps_the_command_as_it_is()
    {
        var wrapped = UserScope.Wrap(Tmux.Attach(Launch));

        Assert.Equal(UserScope.Program, wrapped.FileName);
        Assert.Equal(["--user", "--scope", "--quiet", "--collect", "--", TrayTmux.Program, .. Tmux.Attach(Launch).Arguments],
            wrapped.Arguments);
    }

    [Fact]
    public void A_scope_is_tried_only_with_a_runtime_folder_and_counts_only_when_the_trial_ran()
    {
        var runtime = Path.GetTempPath();
        var ran = new List<ProcessStartSpec>();

        Assert.False(UserScope.IsAvailable(new Runner(0, ran), null));
        Assert.False(UserScope.IsAvailable(new Runner(0, ran), Path.Combine(runtime, Guid.NewGuid().ToString("N"))));
        Assert.Empty(ran);
        Assert.False(UserScope.IsAvailable(new Runner(1, ran), runtime));
        Assert.True(UserScope.IsAvailable(new Runner(0, ran), runtime));
        Assert.Equal(["--user", "--scope", "--quiet", "--collect", "--", "true"], ran[^1].Arguments);
    }

    private sealed class Runner(int exitCode, List<ProcessStartSpec> ran) : ICommandRunner
    {
        public CommandResult Run(ProcessStartSpec spec, string? input = null)
        {
            ran.Add(spec);
            return new CommandResult(exitCode, "", "");
        }
    }
}
