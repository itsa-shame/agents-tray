using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Hub;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Claude;

/// <summary>
///     Plays Claude Code: <c>--version</c>; <c>install [target]</c> (<see cref="ClaudeInstaller" />); <c>setup-token</c>
///     (<see cref="ClaudeSetupToken" />); otherwise an
///     interactive session in the current folder (a new one, or the one <c>--resume</c> names) that runs the background
///     updater (<see cref="ClaudeUpdater" />), registers with the hub and follows its steps — <c>prompt</c>,
///     <c>status</c>, <c>statusline</c>, <c>rename</c>, <c>shell</c> (a long <c>!</c> command:
///     <see cref="ShellChildren" />), <c>exit</c> — writing the files Claude Code writes and sending what it sends
///     (<see cref="ClaudeBackend" />), until told to exit or the hub goes away.
/// </summary>
public sealed class ClaudeEmulator(IReadOnlyList<string> args, HubClient hub) : ScriptedAgent(hub)
{
    public const string DefaultVersion = "2.1.0";
    private readonly Cloud _cloud = Cloud.FromEnvironment();
    private ClaudeBackend? _backend;
    private ClaudeHome? _claude;
    private ClaudeSession? _session;
    private ClaudeState _state = ClaudeState.Initial;

    public async Task<int> RunAsync()
    {
        if (args.Contains("--version") || args.Contains("-v"))
        {
            Console.WriteLine($"{EmulatorVersion.Of(DefaultVersion)} (Claude Code)");
            return 0;
        }

        if (SandboxHome.Home() is not { } home) return SandboxHome.OutsideSandbox;

        var version = EmulatorVersion.Of(DefaultVersion);
        var installer = new ClaudeInstaller(_cloud, home);
        if (args.Count > 0 && args[0] == "install") return await installer.RunAsync(version, args.Count > 1 ? args[1] : null);
        if (args.Count > 0 && args[0] == "setup-token") return await new ClaudeSetupToken(_cloud, Console.In).RunAsync();

        _claude = ClaudeHome.For(home);
        _session = new ClaudeSession(_claude, Arguments.ValueAfter(args, "--resume") ??
                                              Arguments.ValueAfter(args, "-r") ?? Guid.NewGuid().ToString(),
            Environment.CurrentDirectory, version);
        _backend = new ClaudeBackend(_cloud, _session.SessionId, version);
        _session.WriteSessionFile(_state);
        try
        {
            await _backend.SendTelemetryAsync("tengu_init", new JsonObject { ["entrypoint"] = "cli" });
            var updated = await new ClaudeUpdater(installer, ClaudeSettings.Read(_claude)).CheckAsync(version);
            var description = Describe(_session, version);
            description["updatedTo"] = updated;
            return await FollowScriptAsync(description);
        }
        finally
        {
            _session.RemoveSessionFile();
            await _backend.SendTelemetryAsync("tengu_exit", new JsonObject());
            Hub.Dispose();
            _cloud.Dispose();
        }
    }

    protected override async Task ExecuteAsync(AgentCommand command, JsonObject result)
    {
        var session = _session!;
        switch (command.Type)
        {
            case "prompt":
                await PromptAsync(command, session, result);
                break;
            case "status":
                SetState(_state with { Status = command.String("value") == "busy" ? "busy" : "idle" });
                break;
            case "statusline":
                _state = _state with { Limits = command.Object("limits")?.DeepClone() as JsonObject ?? _state.Limits };
                result["statusLineExit"] = await StatusLineRunner.RunAsync(_claude!, session, _state);
                break;
            case "rename":
                SetState(_state with { Name = command.String("name") });
                break;
            case "shell":
                var (shellPid, programPid) = await ShellChildren.StartAsync((int)(command.Long("seconds") ?? 900));
                result["shellPid"] = shellPid;
                result["programPid"] = programPid;
                break;
            default:
                throw new InvalidOperationException($"claude emulator: no step '{command.Type}'.");
        }
    }

    /// <summary>
    ///     A turn: busy, the prompt into the transcript, the Messages API call (at least <c>workMs</c> long), the reply with
    ///     the context the backend reported (the step's <c>contextTokens</c> when there is no hub), the title when given,
    ///     idle, the telemetry, and the status line with the backend's rate limits.
    /// </summary>
    private async Task PromptAsync(AgentCommand command, ClaudeSession session, JsonObject result)
    {
        var text = command.String("text") ?? "hello";
        var model = command.String("model") ?? _state.Model;
        var contextTokens = command.Long("contextTokens") ?? _state.UsedTokens + 1500;
        SetState(_state with { Status = "busy" });
        var promptUuid = session.AppendPrompt(text, _state.LastUuid);
        var work = Task.Delay(TimeSpan.FromMilliseconds(command.Long("workMs") ?? 800));
        var reply = await _backend!.TurnAsync(model, text, command.String("reply") ?? "OK", contextTokens);
        await work;

        var used = reply.UsedTokens ?? contextTokens;
        var replyUuid = session.AppendReply(reply.Text.Length > 0 ? reply.Text : "OK", model, used, promptUuid);
        if (command.String("title") is { } title) session.AppendTitle(title);

        SetState(_state with
        {
            Status = "idle",
            Model = model,
            UsedTokens = used,
            ContextWindow = command.Long("contextWindow") ?? _state.ContextWindow,
            LastUuid = replyUuid,
            Limits = reply.Limits ?? command.Object("limits")?.DeepClone() as JsonObject ?? _state.Limits
        });
        await _backend.SendTelemetryAsync("tengu_api_success", new JsonObject
        {
            ["model"] = model, ["inputTokens"] = used, ["status"] = reply.Status
        });
        result["apiStatus"] = reply.Status;
        result["reply"] = reply.Text;
        result["statusLineExit"] = await StatusLineRunner.RunAsync(_claude!, session, _state);
    }

    private void SetState(ClaudeState state)
    {
        _state = state;
        _session!.WriteSessionFile(state);
    }

    /// <summary>What the hub learns at registration; secrets only as present or not.</summary>
    private JsonObject Describe(ClaudeSession session, string version)
    {
        return new JsonObject
        {
            ["kind"] = "claude",
            ["pid"] = session.Pid,
            ["sessionId"] = session.SessionId,
            ["cwd"] = session.Cwd,
            ["version"] = version,
            ["args"] = Arguments.ToJson(args),
            ["account"] = Environment.GetEnvironmentVariable("AGENTS_TRAY_ACCOUNT"),
            ["hasToken"] = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CLAUDE_CODE_OAUTH_TOKEN")),
            ["telemetry"] = _backend!.TelemetryEnabled,
            ["executable"] = Environment.ProcessPath,
            ["env"] = EnvironmentReport.Current()
        };
    }
}
