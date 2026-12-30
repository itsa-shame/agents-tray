using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Sandbox.Clients.Backends;
using AgentsToolkit.Sandbox.Clients.Hub;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Claude;
using AgentsToolkit.Sandbox.Services.Claude.Models;
using AgentsToolkit.Sandbox.Storage;
using AgentsToolkit.Sandbox.Storage.Claude;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Agents;

/// <summary>
///     Plays Claude Code: <c>--version</c>; <c>install [target]</c> (<see cref="ClaudeInstaller" />); <c>auth login</c>
///     and <c>auth status</c> (<see cref="ClaudeLogin" />); otherwise an interactive session in the current folder (a new one, or the one
///     <c>--resume</c> names), or a run without a terminal (<c>--print</c>), that runs the background updater (<see cref="ClaudeUpdater" />), registers with the hub and
///     follows its steps — <c>prompt</c>, <c>status</c>, <c>statusline</c>, <c>rename</c>, <c>shell</c> (a long <c>!</c>
///     command: <see cref="ShellChildren" />), <c>exit</c> — writing the files Claude Code writes
///     (<see cref="ClaudeSessionFiles" />) and sending what it sends (<see cref="ClaudeBackend" />), until told to exit or
///     the hub goes away.
/// </summary>
public sealed class ClaudeEmulator(EmulatorContext context)
    : ScriptedAgent(context.Hub, context.Logs.CreateLogger<ClaudeEmulator>()), IEmulator
{
    public const string DefaultVersion = "2.1.0";

    /// <summary>What Claude Code writes to its session file's <c>status</c>.</summary>
    private static readonly string[] Statuses = ["busy", "idle", "waiting", "shell"];
    private string _answer = "OK";
    private ClaudeBackend? _backend;
    private ClaudeSessionFiles? _session;
    private ClaudeState _state = ClaudeState.Initial;
    private ClaudeStatusLine? _statusLine;

    public async Task<int> RunAsync()
    {
        var args = context.Args;
        if (args.Contains("--version") || args.Contains("-v"))
        {
            Logger.LogInformation("{Version} (Claude Code)", EmulatorVersion.Of(DefaultVersion));
            return 0;
        }

        if (SandboxHome.Home(Logger) is not { } home) return ExitCodes.OutsideSandbox;

        var version = EmulatorVersion.Of(DefaultVersion);
        var installer = new ClaudeInstaller(context.Cloud, home);
        if (args.Count > 0 && args[0] == "install") return await InstallAsync(installer, version, args.Count > 1 ? args[1] : null);
        if (args.Count > 1 && args[0] == "auth")
        {
            var login = new ClaudeLogin(context.Cloud, ClaudeHome.For(home), context.Logs.CreateLogger<ClaudeLogin>());
            return args[1] == "login" ? await login.LoginAsync() : login.Status();
        }

        return args.Contains("--print")
            ? await RunHeadlessAsync(ClaudeHome.For(home), version)
            : await RunSessionAsync(ClaudeHome.For(home), installer, version);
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
                SetState(_state with { Status = command.String("value") is { } value && Statuses.Contains(value) ? value : "idle" });
                break;
            case "statusline":
                _state = _state with { Limits = command.Object("limits")?.DeepClone() as JsonObject ?? _state.Limits };
                result["statusLineExit"] = await _statusLine!.RunAsync(session, _state);
                break;
            case "rename":
                SetState(_state with { Name = command.String("name") });
                break;
            case "answer":
                _answer = command.String("text") ?? "OK";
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

    /// <summary><c>claude install</c>: the result as Claude Code prints it.</summary>
    private async Task<int> InstallAsync(ClaudeInstaller installer, string version, string? target)
    {
        var result = await installer.InstallAsync(version, target);
        if (!result.Installed)
        {
            Logger.LogError("{Error}", result.Error);
            return ClaudeInstaller.Failed;
        }

        Logger.LogInformation("✔ Claude Code successfully installed!  Version: {Version}  Location: {Launcher}",
            result.Version, installer.Launcher);
        return 0;
    }

    /// <summary>
    ///     <c>claude --print --output-format json</c>: the prompt from standard input, told to the hub at registration
    ///     (<c>headless</c>); at the <c>exit</c> step the result as Claude Code prints it, with the text of an
    ///     <c>answer</c> step. It writes no session file.
    /// </summary>
    private async Task<int> RunHeadlessAsync(ClaudeHome claude, string version)
    {
        var prompt = await Console.In.ReadToEndAsync();
        var session = new ClaudeSessionFiles(claude, Guid.NewGuid().ToString(), Environment.CurrentDirectory, version);
        _session = session;
        _backend = new ClaudeBackend(context.Cloud, session.SessionId, version);
        var description = Describe(session, version);
        description["headless"] = prompt;
        var code = await FollowScriptAsync(description, false);
        if (code == 0)
        {
            await using var output = Console.OpenStandardOutput();
            var result = new JsonObject
                { ["type"] = "result", ["session_id"] = session.SessionId, ["result"] = _answer };
            await output.WriteAsync(System.Text.Encoding.UTF8.GetBytes(result.ToJsonString() + "\n"));
        }

        return code;
    }

    private async Task<int> RunSessionAsync(ClaudeHome claude, ClaudeInstaller installer, string version)
    {
        var args = context.Args;
        var sessionId = Arguments.ValueAfter(args, "--resume") ?? Arguments.ValueAfter(args, "-r") ??
                        Guid.NewGuid().ToString();
        var session = new ClaudeSessionFiles(claude, sessionId, Environment.CurrentDirectory, version);
        var backend = new ClaudeBackend(context.Cloud, session.SessionId, version);
        _session = session;
        _backend = backend;
        _statusLine = new ClaudeStatusLine(claude, context.Logs.CreateLogger<ClaudeStatusLine>());
        session.WriteSessionFile(_state);
        try
        {
            await backend.SendTelemetryAsync("tengu_init", new JsonObject { ["entrypoint"] = "cli" });
            var updater = new ClaudeUpdater(installer, ClaudeSettings.Read(claude),
                context.Logs.CreateLogger<ClaudeUpdater>());
            var updated = await updater.CheckAsync(version);
            var description = Describe(session, version);
            description["updatedTo"] = updated;
            return await FollowScriptAsync(description);
        }
        finally
        {
            session.RemoveSessionFile();
            await backend.SendTelemetryAsync("tengu_exit", new JsonObject());
        }
    }

    /// <summary>
    ///     A turn: busy, the prompt into the transcript, the Messages API call (at least <c>workMs</c> long), the reply with
    ///     the context the backend reported (the step's <c>contextTokens</c> when there is no hub), the title when given,
    ///     idle, the telemetry, and the status line with the backend's rate limits.
    /// </summary>
    private async Task PromptAsync(AgentCommand command, ClaudeSessionFiles session, JsonObject result)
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
        result["statusLineExit"] = await _statusLine!.RunAsync(session, _state);
    }

    private void SetState(ClaudeState state)
    {
        _state = state;
        _session!.WriteSessionFile(state);
    }

    /// <summary>What the hub learns at registration; secrets only as present or not.</summary>
    private JsonObject Describe(ClaudeSessionFiles session, string version)
    {
        return new JsonObject
        {
            ["kind"] = AgentKinds.CommandName(AgentKind.Claude),
            ["pid"] = session.Pid,
            ["sessionId"] = session.SessionId,
            ["cwd"] = session.Cwd,
            ["version"] = version,
            ["args"] = Arguments.ToJson(context.Args),
            ["account"] = Environment.GetEnvironmentVariable("AGENTS_TOOLKIT_ACCOUNT"),
            ["hasToken"] = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CLAUDE_CODE_OAUTH_TOKEN")),
            ["telemetry"] = _backend!.TelemetryEnabled,
            ["executable"] = Environment.ProcessPath,
            ["env"] = EnvironmentReport.Current()
        };
    }
}
