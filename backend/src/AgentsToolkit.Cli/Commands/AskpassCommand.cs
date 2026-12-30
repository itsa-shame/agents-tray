using System.Text;
using AgentsToolkit.Client;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     ssh's askpass helper while the tray sets a server up (docs/remote-agents/PLAN.md, decision 10): ssh runs the CLI
///     itself as <c>SSH_ASKPASS</c> with the prompt as its only argument, so Program comes here whenever
///     <c>AGENTS_TOOLKIT_ASKPASS</c> is set. A password prompt is answered with what the running backend holds for that
///     reference, on stdout, followed by a newline; nothing else is ever printed, and neither the password nor the
///     reference is logged. Any other prompt, or no answer, ends with 1 and an empty stdout, so ssh's login fails.
/// </summary>
internal sealed class AskpassCommand(AppPaths paths) : Command
{
    public override string Name => "askpass";

    public override string Usage =>
        """
        askpass <prompt>
            ssh's askpass helper while the tray sets a server up (SSH_ASKPASS, with AGENTS_TOOLKIT_ASKPASS set): prints
            the password the tray holds for this setup, nothing else.
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override int MaxPositionals => 1;

    public static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Whether ssh runs the CLI as its askpass helper: the reference is set, and no command of the CLI is named.</summary>
    public static bool IsAsked(IReadOnlyList<string> args, IEnumerable<string> commandNames)
    {
        return Environment.GetEnvironmentVariable(AskpassEnvironment.ReferenceVariable) is { Length: > 0 } &&
               !(args is [var first, ..] && commandNames.Contains(first, StringComparer.Ordinal));
    }

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var reference = Environment.GetEnvironmentVariable(AskpassEnvironment.ReferenceVariable);
        if (string.IsNullOrEmpty(reference))
            throw new CommandFailure(
                $"askpass: {AskpassEnvironment.ReferenceVariable} is not set; ssh runs this only while the tray sets a server up.");

        var prompt = arguments.Positionals.FirstOrDefault() ?? "";
        if (!AskpassPrompts.IsPassword(prompt))
            throw new CommandFailure($"askpass: not a password prompt, left unanswered: {Shown(prompt)}");

        var instance = Environment.GetEnvironmentVariable(AskpassEnvironment.InstanceVariable) is { Length: > 0 } given
            ? given
            : Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder);
        var password = await AskAsync(instance, reference, prompt, logger);
        await using (var output = Console.OpenStandardOutput())
        {
            await output.WriteAsync(Encoding.UTF8.GetBytes(password + "\n"));
        }

        logger.LogInformation("askpass: answered \"{Prompt}\"", Shown(prompt));
        return ExitCodes.Ok;
    }

    private static async Task<string> AskAsync(string instance, string reference, string prompt, ILogger logger)
    {
        using var timeout = new CancellationTokenSource(AnswerTimeout);
        try
        {
            var connector = new BackendConnector(new BackendClientOptions(instance, "agents-toolkit-cli askpass"), logger);
            var (connection, _) = await connector.ConnectAsync(new RpcHandlers(), timeout.Token);
            await using (connection)
            {
                return await connection.CallAsync<string>(BackendProtocol.AskpassPassword,
                    RpcArgs.Of("reference", reference, "prompt", prompt), timeout.Token);
            }
        }
        catch (BackendException error)
        {
            throw new CommandFailure($"askpass: the backend gave no password: {error.Message}", cause: error);
        }
        catch (OperationCanceledException error)
        {
            throw new CommandFailure($"askpass: the backend did not answer within {AnswerTimeout.TotalSeconds:0} s.",
                cause: error);
        }
    }

    /// <summary>A prompt as the log may show it: one line, cut (ssh's prompts name a user and a host, no secret).</summary>
    private static string Shown(string prompt)
    {
        var line = prompt.ReplaceLineEndings(" ").Trim();
        return line.Length <= 120 ? line : line[..120] + "…";
    }
}
