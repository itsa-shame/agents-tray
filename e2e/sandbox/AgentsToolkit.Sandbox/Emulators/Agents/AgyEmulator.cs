using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Sandbox.Clients.Backends;
using AgentsToolkit.Sandbox.Clients.Hub;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Agy;
using AgentsToolkit.Sandbox.Services.Agy.Models;
using AgentsToolkit.Sandbox.Storage;
using AgentsToolkit.Sandbox.Storage.Agy;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Agents;

/// <summary>
///     Plays the Antigravity CLI: <c>--version</c>; <c>install</c> (<see cref="AgyInstaller" />); otherwise an interactive
///     session in the current folder on its folder (<c>--gemini_dir</c>), signed in first when that folder has no login
///     (<see cref="AgySignIn" />) — a new conversation or the one <c>--conversation</c> names — that loads its plan,
///     reports every state change to the status-line command (<see cref="AgyStatusLine" />), and follows the hub's steps
///     (<c>prompt</c>, <c>status</c>, <c>confirm</c>, <c>exit</c>), writing the CLI's history, conversations and
///     last-conversation cache (<see cref="AgyHome" />) and sending what agy sends (<see cref="AgyBackend" />).
/// </summary>
public sealed class AgyEmulator(EmulatorContext context)
    : ScriptedAgent(context.Hub, context.Logs.CreateLogger<AgyEmulator>()), IEmulator
{
    public const string DefaultVersion = "1.5.18";
    public const int AgySignInFailed = 41;
    private readonly string _cwd = Environment.CurrentDirectory;
    private AgyBackend? _backend;
    private string _conversationId = "";
    private AgyHome? _home;
    private AgyStatus _status = AgyStatus.Initial;
    private AgyStatusLine? _statusLine;
    private string _version = DefaultVersion;

    public async Task<int> RunAsync()
    {
        var args = context.Args;
        if (Arguments.Has(args, "--version", "-v"))
        {
            Logger.LogInformation("agy version {Version}", EmulatorVersion.Of(DefaultVersion));
            return 0;
        }

        if (SandboxHome.Home(Logger) is not { } home) return ExitCodes.OutsideSandbox;

        _version = EmulatorVersion.Of(DefaultVersion);
        if (args.Count > 0 && args[0] == "install")
        {
            var target = AgyInstaller.Install(home, Arguments.ValueAfter(args, "--dir") ?? Arguments.ValueAfter(args, "-d"));
            Logger.LogInformation("Antigravity CLI {Version} installed to {Target}", _version, target);
            return 0;
        }

        return await RunSessionAsync(home);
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

    private async Task<int> RunSessionAsync(string home)
    {
        var args = context.Args;
        var agy = AgyHome.For(home, Arguments.ValueAfter(args, "--gemini_dir") ?? Arguments.ValueAfter(args, "-gemini_dir"));
        _home = agy;
        _conversationId = Arguments.ValueAfter(args, "--conversation") ?? Guid.NewGuid().ToString();
        _statusLine = new AgyStatusLine(agy, context.Logs.CreateLogger<AgyStatusLine>());
        var backend = new AgyBackend(context.Cloud, agy, _conversationId, _version, Arguments.Has(args, "--disable-telemetry"));
        _backend = backend;
        if (!await new AgySignIn(context.Cloud, agy, context.Logs.CreateLogger<AgySignIn>()).EnsureAsync())
            return AgySignInFailed;

        await backend.CheckForUpdateAsync();
        var tier = await backend.LoadCodeAssistAsync();
        await SetStatusAsync(_status with { State = "idle", PlanTier = tier });
        await backend.SendTelemetryAsync("agy_cli_session_start", new JsonObject { ["plan_tier"] = tier });
        return await FollowScriptAsync(new JsonObject
        {
            ["kind"] = AgentKinds.CommandName(AgentKind.Antigravity),
            ["pid"] = Environment.ProcessId,
            ["sessionId"] = _conversationId,
            ["cwd"] = _cwd,
            ["version"] = _version,
            ["args"] = Arguments.ToJson(args),
            ["geminiDir"] = agy.GeminiDir,
            ["signedIn"] = File.Exists(agy.TokenFile),
            ["telemetry"] = backend.TelemetryEnabled,
            ["executable"] = Environment.ProcessPath,
            ["env"] = EnvironmentReport.Current()
        });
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
        home.AppendHistory(text, _cwd);
        home.AppendMessage(_conversationId, "user", text);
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
        return await _statusLine!.RunAsync(_conversationId, _cwd, status, _version);
    }
}
