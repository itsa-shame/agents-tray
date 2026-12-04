using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Cli.Tests;

/// <summary>
///     The built CLI run as a process on a scratch home: what a terminal or an agent sees of it, and what lands in its
///     data folder. Only commands that keep to the data folder: the home itself cannot be moved on Windows.
/// </summary>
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
    public async Task Run_takes_the_settings_from_the_running_app_without_opening_the_database()
    {
        var agent = FakeAgent();
        var app = new AppRequests(new LaunchSettings(new AgentVersionPref(agent, null), Work, [Plan]));
        var transport = InstanceTransports.For(Host.Current, _paths.InstanceDir);
        using var instance = SingleInstance.TryAcquire(_paths.InstanceDir, transport, app);

        var result = await RunAsync(null, RunWorkWithPlan);

        Assert.Equal(new CliResult(0, "", ""), result);
        Assert.Equal([new LaunchQuery(AgentKind.Codex, "work", "plan")], app.Queries);
        Assert.Equal(["--model gpt-5", _paths.FolderFor(AgentKind.Codex, "work")], AgentSaw());
        Assert.False(File.Exists(_paths.DatabaseFile));
    }

    [Fact]
    public async Task Without_the_app_run_reads_the_database()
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

    private async Task<CliResult> RunAsync(string? input, params string[] args)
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

        using var process = Process.Start(info) ?? throw new InvalidOperationException("The CLI did not start.");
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

    private sealed record CliResult(int Code, string Output, string Error);

    /// <summary>The running app's side: answers every launch with <paramref name="answer" /> and keeps the questions.</summary>
    private sealed class AppRequests(LaunchSettings answer) : IInstanceRequests
    {
        public ConcurrentQueue<LaunchQuery> Queries { get; } = new();

        public void Deliver(InstanceMessage message)
        {
        }

        public LaunchSettings Answer(LaunchQuery query)
        {
            Queries.Enqueue(query);
            return answer;
        }
    }
}
