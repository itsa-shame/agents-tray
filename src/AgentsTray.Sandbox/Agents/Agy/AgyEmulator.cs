using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Hub;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Agy;

/// <summary>
///     Plays the Antigravity CLI: <c>--version</c>; otherwise an interactive session in the current folder on its
///     folder (<c>--gemini_dir</c>), signed in first when that folder has no login (<see cref="AgySignIn" />) — a new
///     conversation or the one <c>--conversation</c> names — that loads its plan,
///     reports every state change to the status-line command, and follows the hub's steps (<c>prompt</c>, <c>status</c>,
///     <c>confirm</c>, <c>exit</c>), writing the CLI's history, conversations and last-conversation cache and sending
///     what agy sends (<see cref="AgyBackend" />).
/// </summary>
public sealed class AgyEmulator(IReadOnlyList<string> args, HubClient hub) : ScriptedAgent(hub)
{
    public const string DefaultVersion = "1.5.18";
    public const int AgySignInFailed = 41;
    private readonly Cloud _cloud = Cloud.FromEnvironment();
    private readonly string _cwd = Environment.CurrentDirectory;
    private AgyBackend? _backend;
    private string _conversationId = "";
    private AgyHome? _home;
    private AgyStatus _status = AgyStatus.Initial;
    private string _version = DefaultVersion;

    public async Task<int> RunAsync()
    {
        if (Arguments.Has(args, "--version", "-v"))
        {
            Console.WriteLine($"agy version {EmulatorVersion.Of(DefaultVersion)}");
            return 0;
        }

        if (SandboxHome.Home() is not { } home) return SandboxHome.OutsideSandbox;

        _version = EmulatorVersion.Of(DefaultVersion);
        if (args.Count > 0 && args[0] == "install")
            return AgyInstaller.Run(home, _version, Arguments.ValueAfter(args, "--dir") ?? Arguments.ValueAfter(args, "-d"));

        _home = AgyHome.For(home, Arguments.ValueAfter(args, "--gemini_dir") ?? Arguments.ValueAfter(args, "-gemini_dir"));
        _conversationId = Arguments.ValueAfter(args, "--conversation") ?? Guid.NewGuid().ToString();
        _backend = new AgyBackend(_cloud, _home, _conversationId, _version, Arguments.Has(args, "--disable-telemetry"));
        try
        {
            if (!await new AgySignIn(_cloud, _home).EnsureAsync()) return AgySignInFailed;
            await _backend.CheckForUpdateAsync();
            var tier = await _backend.LoadCodeAssistAsync();
            await SetStatusAsync(_status with { State = "idle", PlanTier = tier });
            await _backend.SendTelemetryAsync("agy_cli_session_start", new JsonObject { ["plan_tier"] = tier });
            return await FollowScriptAsync(new JsonObject
            {
                ["kind"] = "agy",
                ["pid"] = Environment.ProcessId,
                ["sessionId"] = _conversationId,
                ["cwd"] = _cwd,
                ["version"] = _version,
                ["args"] = Arguments.ToJson(args),
                ["geminiDir"] = _home.GeminiDir,
                ["signedIn"] = File.Exists(_home.TokenFile),
                ["telemetry"] = _backend.TelemetryEnabled,
                ["executable"] = Environment.ProcessPath,
                ["env"] = EnvironmentReport.Current()
            });
        }
        finally
        {
            Hub.Dispose();
            _cloud.Dispose();
        }
    }

    protected override async Task ExecuteAsync(AgentCommand command, JsonObject result)
    {
        switch (command.Type)
        {
            case "prompt":
                await PromptAsync(command, result);
                break;
            case "status":
                result["statusLineExit"] = await SetStatusAsync(_status with { State = command.String("value") ?? "idle" });
                break;
            case "confirm":
                result["statusLineExit"] = await SetStatusAsync(_status with { ConfirmationPending = true });
                break;
            default:
                throw new InvalidOperationException($"agy emulator: no step '{command.Type}'.");
        }
    }

    /// <summary>
    ///     A turn: working, the prompt into the history and the conversation, the Code Assist call (at least <c>workMs</c>
    ///     long) and the quota after it, idle with the context, the title and the quota, and the usage statistics.
    /// </summary>
    private async Task PromptAsync(AgentCommand command, JsonObject result)
    {
        var home = _home!;
        var text = command.String("text") ?? "hello";
        var model = command.String("model") ?? _status.Model;
        var contextTokens = command.Long("contextTokens") ?? _status.UsedTokens + 1500;
        await SetStatusAsync(_status with { State = "working", Model = model, ConfirmationPending = false });
        AtomicFile.AppendLine(home.HistoryFile, new JsonObject
        {
            ["display"] = text, ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), ["workspace"] = _cwd
        }.ToJsonString());
        AtomicFile.AppendLine(Path.Combine(home.ConversationsDir, _conversationId + ".jsonl"),
            new JsonObject { ["role"] = "user", ["text"] = text }.ToJsonString());
        home.SetLastConversation(_cwd, _conversationId);

        var work = Task.Delay(TimeSpan.FromMilliseconds(command.Long("workMs") ?? 800));
        var reply = await _backend!.TurnAsync(model, text, command.String("reply") ?? "Done.", contextTokens);
        await work;
        result["statusLineExit"] = await SetStatusAsync(_status with
        {
            State = "idle",
            Title = command.String("title") ?? _status.Title,
            ModelName = command.String("modelName") ?? (model == AgyStatus.DefaultModel ? AgyStatus.DefaultModelName : model),
            UsedTokens = reply.UsedTokens ?? contextTokens,
            ContextWindow = command.Long("contextWindow") ?? _status.ContextWindow,
            Quota = reply.Limits ?? command.Object("quota")?.DeepClone() as JsonObject ?? _status.Quota
        });
        await _backend.SendTelemetryAsync("agy_cli_api_response", new JsonObject
        {
            ["model"] = model, ["prompt_tokens"] = _status.UsedTokens, ["status"] = reply.Status
        });
        result["apiStatus"] = reply.Status;
    }

    private async Task<int?> SetStatusAsync(AgyStatus status)
    {
        _status = status;
        return await AgyStatusLine.RunAsync(_home!, _conversationId, _cwd, status, _version);
    }
}
