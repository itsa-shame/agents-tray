using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Sandbox.Clients.Backends;
using AgentsToolkit.Sandbox.Clients.Hub;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Codex;
using AgentsToolkit.Sandbox.Storage;
using AgentsToolkit.Sandbox.Storage.Codex;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Agents;

/// <summary>
///     Plays the Codex CLI: <c>--version</c> / <c>-V</c>; <c>login</c> (<see cref="CodexLogin" />); otherwise an
///     interactive session (the TUI) in the current folder — a new thread, or the one <c>resume &lt;id&gt;</c> names —
///     whose process the app finds by its name, folder, arguments and CODEX_HOME. It checks for an update, then follows
///     the hub's steps — <c>prompt</c>, <c>rename</c>, <c>exit</c> — writing the rollout and the thread names as Codex
///     does (<see cref="CodexRollout" />) and sending what Codex sends (<see cref="CodexBackend" />).
/// </summary>
public sealed class CodexEmulator(EmulatorContext context)
    : ScriptedAgent(context.Hub, context.Logs.CreateLogger<CodexEmulator>()), IEmulator
{
    public const string DefaultVersion = "0.172.0";
    public const string DefaultModel = "gpt-5.5-codex";
    public const long DefaultWindow = 258_400;
    private CodexBackend? _backend;
    private CodexRollout? _rollout;
    private long _usedTokens;

    public async Task<int> RunAsync()
    {
        var args = context.Args;
        if (Arguments.Has(args, "--version", "-V"))
        {
            Logger.LogInformation("codex-cli {Version}", EmulatorVersion.Of(DefaultVersion));
            return 0;
        }

        if (SandboxHome.Home(Logger) is not { } home) return ExitCodes.OutsideSandbox;

        var version = EmulatorVersion.Of(DefaultVersion);
        var codex = CodexHome.For(home);
        // The tray puts its options before the command (`-c analytics.enabled=false login`), as codex takes them.
        if (Command(args) == "login")
            return await new CodexLogin(context.Cloud, codex, context.Logs.CreateLogger<CodexLogin>()).RunAsync();

        var resumed = args.Count >= 2 && args[0] == "resume" ? args[1] : null;
        var rollout = new CodexRollout(codex, resumed ?? Guid.NewGuid().ToString(), Environment.CurrentDirectory, version);
        var backend = new CodexBackend(context.Cloud, codex, rollout.ThreadId, version);
        _rollout = rollout;
        _backend = backend;
        await backend.CheckForUpdateAsync();
        return await FollowScriptAsync(new JsonObject
        {
            ["kind"] = AgentKinds.CommandName(AgentKind.Codex),
            ["pid"] = Environment.ProcessId,
            ["sessionId"] = rollout.ThreadId,
            ["cwd"] = Environment.CurrentDirectory,
            ["version"] = version,
            ["args"] = Arguments.ToJson(args),
            ["codexHome"] = codex.Folder,
            ["signedIn"] = File.Exists(codex.AuthFile),
            ["analytics"] = backend.AnalyticsEnabled,
            ["executable"] = Environment.ProcessPath,
            ["env"] = EnvironmentReport.Current()
        });
    }

    /// <summary>The first word that is not a <c>-c key=value</c> option: the subcommand, or null without one.</summary>
    private static string? Command(IReadOnlyList<string> args)
    {
        var at = 0;
        while (at + 1 < args.Count && args[at] == "-c") at += 2;

        return at < args.Count ? args[at] : null;
    }

    protected override async Task ExecuteAsync(AgentCommand command, JsonObject result)
    {
        var rollout = _rollout!;
        switch (command.Type)
        {
            case "prompt":
                await PromptAsync(command, rollout, result);
                break;
            case "rename":
                rollout.Rename(command.String("name") ?? "");
                break;
            default:
                throw new InvalidOperationException($"codex emulator: no step '{command.Type}'.");
        }
    }

    /// <summary>
    ///     A turn: its start in the rollout, the Responses API call (at least <c>workMs</c> long), the reply with the context
    ///     and the limits the backend reported (the step's when there is no hub), the turn's end, and the analytics.
    /// </summary>
    private async Task PromptAsync(AgentCommand command, CodexRollout rollout, JsonObject result)
    {
        var text = command.String("text") ?? "hello";
        var model = command.String("model") ?? DefaultModel;
        var contextTokens = command.Long("contextTokens") ?? _usedTokens + 1500;
        rollout.AppendTurnStart(model, text);
        var work = Task.Delay(TimeSpan.FromMilliseconds(command.Long("workMs") ?? 800));
        var reply = await _backend!.TurnAsync(model, text, command.String("reply") ?? "Done.", contextTokens);
        await work;
        _usedTokens = reply.UsedTokens ?? contextTokens;
        rollout.AppendTurnEnd(reply.Text.Length > 0 ? reply.Text : "Done.", _usedTokens,
            command.Long("contextWindow") ?? DefaultWindow,
            reply.Limits ?? command.Object("limits")?.DeepClone() as JsonObject);
        await _backend.SendTelemetryAsync("codex_turn_completed", model, _usedTokens);
        result["apiStatus"] = reply.Status;
        result["rollout"] = rollout.Path;
    }
}
