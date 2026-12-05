using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Hub;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Codex;

/// <summary>
///     Plays the Codex CLI: <c>--version</c> / <c>-V</c>; <c>login</c> (<see cref="CodexLogin" />); otherwise an
///     interactive session (the TUI) in the current
///     folder — a new thread, or the one <c>resume &lt;id&gt;</c> names — whose process the app finds by its name, folder,
///     arguments and CODEX_HOME. It checks for an update, then follows the hub's steps — <c>prompt</c>, <c>rename</c>,
///     <c>exit</c> — writing the rollout and the thread names as Codex does and sending what Codex sends
///     (<see cref="CodexBackend" />).
/// </summary>
public sealed class CodexEmulator(IReadOnlyList<string> args, HubClient hub) : ScriptedAgent(hub)
{
    public const string DefaultVersion = "0.172.0";
    public const string DefaultModel = "gpt-5.5-codex";
    public const long DefaultWindow = 258_400;
    private readonly Cloud _cloud = Cloud.FromEnvironment();
    private CodexBackend? _backend;
    private CodexRollout? _rollout;
    private long _usedTokens;

    public async Task<int> RunAsync()
    {
        if (Arguments.Has(args, "--version", "-V"))
        {
            Console.WriteLine($"codex-cli {EmulatorVersion.Of(DefaultVersion)}");
            return 0;
        }

        if (SandboxHome.Home() is not { } home) return SandboxHome.OutsideSandbox;

        var version = EmulatorVersion.Of(DefaultVersion);
        var codex = CodexHome.For(home);
        if (args.Count > 0 && args[0] == "login")
        {
            using var login = Cloud.FromEnvironment();
            return await new CodexLogin(login, codex).RunAsync();
        }

        var resumed = args.Count >= 2 && args[0] == "resume" ? args[1] : null;
        _rollout = new CodexRollout(codex, resumed ?? Guid.NewGuid().ToString(), Environment.CurrentDirectory, version);
        _backend = new CodexBackend(_cloud, codex, _rollout.ThreadId, version);
        try
        {
            await _backend.CheckForUpdateAsync();
            return await FollowScriptAsync(new JsonObject
            {
                ["kind"] = "codex",
                ["pid"] = Environment.ProcessId,
                ["sessionId"] = _rollout.ThreadId,
                ["cwd"] = Environment.CurrentDirectory,
                ["version"] = version,
                ["args"] = Arguments.ToJson(args),
                ["codexHome"] = codex.Folder,
                ["signedIn"] = File.Exists(codex.AuthFile),
                ["analytics"] = _backend.AnalyticsEnabled,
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
        var rollout = _rollout!;
        switch (command.Type)
        {
            case "prompt":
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
                break;
            case "rename":
                rollout.Rename(command.String("name") ?? "");
                break;
            default:
                throw new InvalidOperationException($"codex emulator: no step '{command.Type}'.");
        }
    }
}
