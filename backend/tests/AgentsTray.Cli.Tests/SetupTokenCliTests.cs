using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;

namespace AgentsTray.Cli.Tests;

/// <summary>
///     <c>setup-token</c> as the terminal the tray opens for "Get a token…" sees it (Windows, Linux): the given Claude runs
///     with <c>setup-token</c> on this terminal's streams, then the window waits for Enter, so the token Claude printed stays
///     in sight; the token never reaches the CLI's log.
/// </summary>
[Collection(ProcessCollection.Name)]
public sealed class SetupTokenCliTests : IDisposable
{
    private const string PressEnter = "Press Enter to close this window.";
    private const string CopyHint = "Copy the token above into the Add subscription window";

    /// <summary>What the stand-in prints as its token: shaped like one, made up.</summary>
    private const string FakeToken = "sk-ant-oat01-made-up-for-tests";

    private readonly BuiltCli _cli;
    private readonly TempDir _home = new();
    private readonly AppPaths _paths;

    public SetupTokenCliTests()
    {
        // As in CliProcessTests: without <home>\AppData\Local Windows gives back the real data folder.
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
    public async Task Runs_that_claude_s_setup_token_and_keeps_the_window_with_its_token_until_Enter()
    {
        var claude = FakeClaude(0);

        var result = await _cli.RunAsync("\n", null, "setup-token", "--claude", claude);

        Assert.Equal(0, result.Code);
        Assert.Equal(["setup-token"], ClaudeSaw());
        Assert.Contains(FakeToken, result.Output, StringComparison.Ordinal);
        Assert.Contains(CopyHint, result.Output, StringComparison.Ordinal);
        Assert.EndsWith(PressEnter, result.Output.TrimEnd(), StringComparison.Ordinal);
        var log = File.ReadAllText(Assert.Single(Directory.GetFiles(_paths.LogDir, "cli-*.log")));
        Assert.Contains("setup-token", log, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeToken, log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_claude_that_failed_is_told_and_the_window_still_waits_then_ends_with_0()
    {
        var claude = FakeClaude(3);

        var result = await _cli.RunAsync("\n", null, "setup-token", "--claude", claude);

        Assert.Equal(0, result.Code);
        Assert.Contains("exited with code 3.", result.Output + result.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(CopyHint, result.Output, StringComparison.Ordinal);
        Assert.Contains(PressEnter, result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_claude_that_is_not_there_runs_nothing_and_says_so()
    {
        var missing = _home.Combine("no", "claude");

        var result = await _cli.RunAsync("\n", null, "setup-token", "--claude", missing);

        Assert.Equal(1, result.Code);
        Assert.Contains($"Claude Code is not installed at {missing}.", result.Error, StringComparison.Ordinal);
        Assert.Contains(PressEnter, result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(new string[0], "--claude is required.")]
    [InlineData(new[] { "--claude", "claude" }, "--claude: 'claude' is not a full path.")]
    public async Task Without_a_full_path_to_claude_it_ends_with_the_usage_code(string[] arguments, string problem)
    {
        var result = await _cli.RunAsync("\n", null, ["setup-token", .. arguments]);

        Assert.Equal(2, result.Code);
        Assert.Contains(problem, result.Error, StringComparison.Ordinal);
        Assert.Contains(PressEnter, result.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     A stand-in for Claude Code: writes its arguments to claude.txt in the home, prints <see cref="FakeToken" /> and
    ///     exits with <paramref name="exitCode" />.
    /// </summary>
    private string FakeClaude(int exitCode)
    {
        if (OperatingSystem.IsWindows())
        {
            return Write("claude.cmd",
                $"@echo %*> \"%~dp0claude.txt\"\r\n@echo {FakeToken}\r\n@exit /b {exitCode}\r\n");
        }

        var script = Write("claude",
            $"#!/bin/sh\necho \"$@\" > \"$(dirname \"$0\")/claude.txt\"\necho {FakeToken}\nexit {exitCode}\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return script;
    }

    /// <summary>The arguments the stand-in was given, one line.</summary>
    private IEnumerable<string> ClaudeSaw()
    {
        return File.ReadAllLines(_home.Combine("claude.txt")).Select(line => line.Trim());
    }

    private string Write(string name, string content)
    {
        var file = _home.Combine(name);
        File.WriteAllText(file, content);
        return file;
    }
}
