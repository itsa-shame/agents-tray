using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Cli.Tests;

/// <summary>
///     The built CLI run as a process on a scratch home: what a terminal or an agent sees of it, and what lands in its
///     data folder. Only commands that keep to the data folder: the home itself cannot be moved on Windows.
/// </summary>
[Collection(ProcessCollection.Name)]
public sealed class CliProcessTests : IDisposable
{
    private string[] RunWorkWithPlan =>
        ["run", "--agent", "codex", "--account", "work", "--config", "plan", "--cwd", _home.Path];

    private const string UsageStart = "agents-tray-cli: helper of the Agents tray app.";
    private const string SessionId = "11111111-2222-4333-8444-555555555555";
    private const string ClaudeInput = $$$"""{"session_id":"{{{SessionId}}}","model":{"id":"claude-test-model"}}""";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    private static readonly LaunchConfig Plan = new("plan", "Plan", [new LaunchArgument("--model", "gpt-5")], []);

    private static readonly Account Work =
        new("work", "Work", false, null, DateTimeOffset.UnixEpoch) { Agent = AgentKind.Codex };

    private readonly TempDir _home = new();
    private readonly AppPaths _paths;

    public CliProcessTests()
    {
        // On Windows %LOCALAPPDATA% follows USERPROFILE only when <home>\AppData\Local exists: without it Windows gives
        // back the real one, and the CLI would write into the real data folder.
        var localAppData = _home.Combine("AppData", "Local");
        Directory.CreateDirectory(localAppData);
        _paths = AppPaths.For(Host.Current, _home.Path, localAppData, _home.Combine("share"));
    }

    public void Dispose()
    {
        _home.Dispose();
    }

    [Fact]
    public async Task No_arguments_print_the_usage_on_stderr_with_the_usage_code()
    {
        var result = await RunAsync(null);

        Assert.Equal(2, result.Code);
        Assert.StartsWith(UsageStart, result.Error);
        Assert.Equal("", result.Output);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("help")]
    public async Task Help_prints_the_usage_on_stdout_with_code_0(string help)
    {
        var result = await RunAsync(null, help);

        Assert.Equal(0, result.Code);
        Assert.StartsWith(UsageStart, result.Output);
        Assert.Equal("", result.Error);
    }

    [Fact]
    public async Task A_missing_value_is_named_and_the_window_waits_for_Enter()
    {
        var result = await RunAsync(null, "install", "--agent");

        Assert.Equal(2, result.Code);
        Assert.Contains("--agent needs a value.", result.Error);
        Assert.Contains("Press Enter to close this window.", result.Output);
    }

    [Fact]
    public async Task The_status_line_saves_its_record_prints_nothing_and_leaves_no_log()
    {
        var result = await RunAsync(ClaudeInput, "statusline");

        Assert.Equal(new CliResult(0, "", ""), result);
        Assert.True(File.Exists(Path.Combine(_paths.StatusDir, SessionId + ".json")));
        Assert.False(Directory.Exists(_paths.LogDir));
    }

    [Fact]
    public async Task A_broken_status_line_input_goes_to_the_log_file_only()
    {
        var result = await RunAsync("{ not json", "statusline");

        Assert.Equal(new CliResult(0, "", ""), result);
        var log = File.ReadAllText(Assert.Single(Directory.GetFiles(_paths.LogDir, "cli-*.log")));
        Assert.Contains(
            "ERR AgentsTray.Cli.Commands.StatusLineCommand: The Claude Code status-line input (10 chars) is not JSON",
            log);
    }

    [Fact]
    public async Task Run_takes_the_settings_from_the_running_backend_without_opening_the_database()
    {
        var agent = FakeAgent();
        await using var backend = new FakeBackend(_paths.DataDir, _home.Path,
            new LaunchSettings(new AgentVersionPref(agent, null), Work, [Plan]));

        var result = await RunAsync(null, RunWorkWithPlan);

        Assert.Equal(new CliResult(0, "", ""), result);
        Assert.Equal([new LaunchQuery(AgentKind.Codex, "work", "plan")], backend.Queries);
        Assert.Equal(["--model gpt-5", _paths.FolderFor(AgentKind.Codex, "work")], AgentSaw());
        Assert.False(File.Exists(_paths.DatabaseFile));
    }

    [Fact]
    public async Task Without_the_backend_run_reads_the_database()
    {
        var agent = FakeAgent();
        var defaults = AppConfig.Defaults(_home.Path);
        var initial = AccountsState.Initial(DateTimeOffset.UnixEpoch);
        var store = AppStorage.Open(_paths, defaults, DateTimeOffset.UnixEpoch, NullLogger.Instance);
        var state = new AppState(_paths, defaults, initial, new DatabaseSettingsStore(store));
        state.UpdateConfig(defaults with
        {
            Versions = defaults.Versions.With(AgentKind.Codex, new AgentVersionPref(agent, null)),
            LaunchConfigs = defaults.LaunchConfigs.With(AgentKind.Codex, new AgentLaunchConfigs([Plan], null))
        });
        state.UpdateAccounts(initial with { Accounts = [.. initial.Accounts, Work] });

        var result = await RunAsync(null, RunWorkWithPlan);

        Assert.Equal(new CliResult(0, "", ""), result);
        Assert.Equal(["--model gpt-5", _paths.FolderFor(AgentKind.Codex, "work")], AgentSaw());
    }

    [Fact]
    public async Task A_launch_from_an_ide_uses_its_pass_once_and_a_restored_terminal_starts_nothing()
    {
        const string launch = "0123456789abcdef0123456789abcdef";
        var agent = FakeAgent();
        await using var backend = new FakeBackend(_paths.DataDir, _home.Path,
            new LaunchSettings(new AgentVersionPref(agent, null), Work, [Plan]));
        new IdeLaunchPasses(_paths).WritePass(launch, DateTimeOffset.UtcNow);

        var first = await RunAsync(null, [.. RunWorkWithPlan, "--launch", launch]);

        Assert.Equal(new CliResult(0, "", ""), first);
        Assert.Equal(["--model gpt-5", _paths.FolderFor(AgentKind.Codex, "work")], AgentSaw());
        Assert.Empty(Directory.GetFiles(_paths.IdeLaunchesDir));

        File.Delete(_home.Combine("agent.txt"));
        var again = await RunAsync(null, [.. RunWorkWithPlan, "--launch", launch]);

        Assert.Equal(0, again.Code);
        Assert.Contains("restored by the IDE", again.Output);
        Assert.False(File.Exists(_home.Combine("agent.txt")));
        Assert.Single(backend.Queries); // the second run did not even ask for its settings
    }

    [Fact]
    public async Task A_launch_whose_pass_is_too_old_starts_nothing()
    {
        const string launch = "fedcba9876543210fedcba9876543210";
        FakeAgent();
        var requests = new IdeLaunchPasses(_paths);
        requests.WritePass(launch, DateTimeOffset.UtcNow);
        File.SetLastWriteTimeUtc(Path.Combine(_paths.IdeLaunchesDir, launch),
            DateTime.UtcNow - IdeLaunchPasses.PassLifetime - TimeSpan.FromMinutes(1));

        var result = await RunAsync(null, [.. RunWorkWithPlan, "--launch", launch]);

        Assert.Equal(0, result.Code);
        Assert.Contains("restored by the IDE", result.Output);
        Assert.False(File.Exists(_home.Combine("agent.txt")));
        Assert.Empty(Directory.GetFiles(_paths.IdeLaunchesDir));
    }

    /// <summary>
    ///     A stand-in for the agent's executable: writes the arguments it was given and its CODEX_HOME to agent.txt in the
    ///     home, and exits with 0.
    /// </summary>
    private string FakeAgent()
    {
        if (OperatingSystem.IsWindows())
            return Write("codex.cmd", "@echo %*> \"%~dp0agent.txt\"\r\n@echo %CODEX_HOME%>> \"%~dp0agent.txt\"\r\n");

        var script = Write("codex",
            "#!/bin/sh\necho \"$@\" > \"$(dirname \"$0\")/agent.txt\"\necho \"$CODEX_HOME\" >> \"$(dirname \"$0\")/agent.txt\"\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return script;
    }

    /// <summary>What the stand-in agent wrote: its arguments, then its CODEX_HOME.</summary>
    private IEnumerable<string> AgentSaw()
    {
        return File.ReadAllLines(_home.Combine("agent.txt")).Select(line => line.Trim());
    }

    private string Write(string name, string content)
    {
        var file = _home.Combine(name);
        File.WriteAllText(file, content);
        return file;
    }

    [Fact]
    public async Task Relay_carries_the_protocol_both_ways_and_prints_nothing_else()
    {
        await using var backend = new FakeBackend(_paths.DataDir, _home.Path, null);
        using var process = Start(null, "relay");

        await process.StandardInput.WriteAsync(
            "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"hello\",\"params\":{\"protocol\":4,\"client\":\"tests\"}}\n");
        await process.StandardInput.FlushAsync();
        var answer = await process.StandardOutput.ReadLineAsync().WaitAsync(Timeout);
        process.StandardInput.Close();
        var rest = await process.StandardOutput.ReadToEndAsync().WaitAsync(Timeout);
        await process.WaitForExitAsync().WaitAsync(Timeout);

        Assert.StartsWith("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocol\":4,", answer);
        Assert.Equal("", rest);
        Assert.Equal(0, process.ExitCode);
    }

    [Fact]
    public async Task Relay_without_a_backend_to_start_tells_stderr_and_fails()
    {
        var result = await RunAsync("", "relay");

        Assert.Equal(1, result.Code);
        Assert.Equal("", result.Output);
        Assert.StartsWith("agents-tray-cli relay: The backend is missing:", result.Error);
    }

    [Fact]
    public async Task As_ssh_s_askpass_helper_it_prints_the_backend_s_password_and_nothing_else()
    {
        await using var backend = new FakeBackend(_paths.DataDir, _home.Path, null);
        backend.Passwords["0123abcd"] = "secret password";

        var result = await RunAsync(null, Askpass("0123abcd"), "root@203.0.113.10's password: ");

        Assert.Equal(new CliResult(0, "secret password\n", ""), result);
        Assert.Equal(["root@203.0.113.10's password: "], backend.Prompts);
        Assert.DoesNotContain("secret password",
            File.ReadAllText(Assert.Single(Directory.GetFiles(_paths.LogDir, "cli-*.log"))));
    }

    [Theory]
    [InlineData("0123abcd", "Enter passphrase for key '/home/user/.ssh/id_ed25519': ")]
    [InlineData("ffff0000", "root@203.0.113.10's password: ")]
    public async Task An_askpass_prompt_it_cannot_answer_leaves_stdout_empty_and_fails(string reference, string prompt)
    {
        await using var backend = new FakeBackend(_paths.DataDir, _home.Path, null);
        backend.Passwords["0123abcd"] = "secret password";

        var result = await RunAsync(null, Askpass(reference), prompt);

        Assert.Equal(new CliResult(1, "", ""), result);
    }

    /// <summary>The variables ssh's askpass helper runs with: the reference, the backend's channel folder.</summary>
    private Dictionary<string, string> Askpass(string reference)
    {
        return new Dictionary<string, string>
        {
            ["AGENTS_TRAY_ASKPASS"] = reference,
            ["AGENTS_TRAY_INSTANCE"] = Path.Combine(_paths.DataDir, "backend")
        };
    }

    private Task<CliResult> RunAsync(string? input, params string[] args)
    {
        return RunAsync(input, null, args);
    }

    private async Task<CliResult> RunAsync(string? input, IReadOnlyDictionary<string, string>? environment,
        params string[] args)
    {
        using var process = Start(environment, args);
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (input is not null) await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();

        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            throw new TimeoutException($"agents-tray-cli {string.Join(' ', args)} did not end within {Timeout}.");
        }

        return new CliResult(process.ExitCode, await output, await error);
    }

    /// <summary>The built CLI started on the scratch home, its standard streams redirected.</summary>
    private Process Start(IReadOnlyDictionary<string, string>? environment, params string[] args)
    {
        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false)
        };
        info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "agents-tray-cli.dll"));
        foreach (var argument in args) info.ArgumentList.Add(argument);

        info.Environment["USERPROFILE"] = _home.Path;
        info.Environment["HOME"] = _home.Path;
        info.Environment["XDG_DATA_HOME"] = _home.Combine("share");
        // A session started by the tray carries its subscription; the test's records belong to none.
        info.Environment.Remove(ClaudeCommand.AccountVariable);
        info.Environment.Remove("AGENTS_TRAY_ASKPASS");
        foreach (var (name, value) in environment ?? new Dictionary<string, string>()) info.Environment[name] = value;

        return Process.Start(info) ?? throw new InvalidOperationException("The CLI did not start.");
    }

    private sealed record CliResult(int Code, string Output, string Error);
}
