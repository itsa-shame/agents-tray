using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Ide;

namespace AgentsToolkit.Cli.Tests;

/// <summary>
///     The CLI's commands of a server's session (docs/remote-agents/PLAN.md, Launching) as a script or a terminal without a
///     terminal device sees them: attach refuses to run without a terminal; run --machine checks its arguments, starts
///     nothing for a terminal restored without its launch's pass, and needs the tray's SSH configuration.
/// </summary>
[Collection(ProcessCollection.Name)]
public sealed class ServerSessionCliTests : IDisposable
{
    private const string Launch = "0123456789abcdef0123456789abcdef";

    private readonly BuiltCli _cli;
    private readonly TempDir _home = new();
    private readonly AppPaths _paths;

    public ServerSessionCliTests()
    {
        var localAppData = _home.Combine("AppData", "Local");
        Directory.CreateDirectory(localAppData);
        _paths = AppPaths.For(Host.Current, _home.Path, localAppData, _home.Combine("share"));
        _cli = new BuiltCli(_home);
    }

    public void Dispose()
    {
        _home.Dispose();
    }

    [Fact]
    public async Task Attach_needs_a_launch_id()
    {
        var result = await _cli.RunAsync(null, null, "attach");

        Assert.Equal(2, result.Code);
        Assert.Contains("attach needs a launch id.", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Attach_without_a_terminal_is_refused_on_stderr_before_tmux_is_asked()
    {
        var result = await _cli.RunAsync(null, null, "attach", Launch);

        Assert.Equal(1, result.Code);
        Assert.Contains("attach needs a terminal: run it through ssh -t.", result.Error, StringComparison.Ordinal);
        Assert.Equal("", result.Output);
        Assert.False(Directory.Exists(Path.Combine(_paths.DataDir, "tmux")));
    }

    [Fact]
    public async Task Attach_reads_the_styled_underlines_flag_as_one_of_its_own()
    {
        var result = await _cli.RunAsync(null, null, "attach", Launch, "--styled-underlines");

        Assert.Equal(1, result.Code);
        Assert.Contains("attach needs a terminal: run it through ssh -t.", result.Error, StringComparison.Ordinal);
        Assert.DoesNotContain("--styled-underlines", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--machine", "build")]
    [InlineData("--machine", "build", "--launch", Launch, "--new")]
    [InlineData("--machine", "Not an id", "--launch", Launch)]
    public async Task A_run_on_a_server_with_its_words_missing_or_wrong_is_a_usage_error(params string[] words)
    {
        var result = await _cli.RunAsync(null, null, ["run", "--cwd", _home.Path, .. words]);

        Assert.Equal(2, result.Code);
        Assert.Contains("Press Enter to close this window.", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_terminal_restored_without_its_launch_s_pass_starts_nothing()
    {
        var result = await _cli.RunAsync(null, null, "run", "--cwd", _home.Path, "--machine", "build", "--launch", Launch);

        Assert.Equal(0, result.Code);
        Assert.Contains("nothing to start", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_run_on_a_server_needs_the_tray_s_ssh_configuration_and_uses_its_pass_up()
    {
        new IdeLaunchPasses(_paths).WritePass(Launch, DateTimeOffset.UtcNow);

        var result = await _cli.RunAsync("\n", null, "run", "--cwd", _home.Path, "--machine", "build", "--launch", Launch,
            "--new", "--server-cwd", "/home/agents-toolkit/projects/site-0a1b2c3d");

        Assert.Equal(1, result.Code);
        Assert.Contains("SSH configuration", result.Error, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(_paths.IdeLaunchesDir, Launch)));
    }
}
