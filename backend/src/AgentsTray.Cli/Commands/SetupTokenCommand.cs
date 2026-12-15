using System.ComponentModel;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs in the terminal the Add subscription window opens for "Get a token…" on Windows and Linux: Claude's
///     <c>claude setup-token</c> in this terminal (shown before it runs; its link, the pasted code and the token in sight),
///     then waits for Enter. The terminal would close as soon as setup-token ended, and the token it printed once with it.
///     The token goes from Claude Code to the screen only: the CLI neither reads nor logs it. Ends with 0 whatever Claude
///     ended with (its code is logged): Windows Terminal keeps a tab whose command failed and offers to run it again, which
///     would start a new token's sign-in.
/// </summary>
internal sealed class SetupTokenCommand : Command
{
    private const string ClaudeOption = "--claude";

    public override string Name => "setup-token";

    public override string Usage =>
        """
        setup-token --claude <path>
            Runs that Claude's setup-token, whose last lines hold the new token; waits for Enter at the end.
        """;

    public override CommandWindow Window => CommandWindow.ToolWindow;

    protected override IReadOnlyCollection<string> Options => [ClaudeOption];

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var claude = arguments.Required(ClaudeOption, Path.IsPathFullyQualified, "a full path");
        if (!File.Exists(claude)) throw new CommandFailure($"Claude Code is not installed at {claude}.");

        logger.LogInformation("Agents tray: a token for a new Claude subscription");
        int code;
        try
        {
            code = RunVisibly(new SwitchPlan.Run(new ProcessStartSpec(claude, ["setup-token"],
                ProcessStartSpec.NoEnvironment, Host.HomeDirectory())), logger);
        }
        catch (Exception failure) when (failure is Win32Exception or IOException or InvalidOperationException)
        {
            throw new CommandFailure(failure.Message, cause: failure);
        }

        if (code == ExitCodes.Ok)
            logger.LogInformation(
                "Copy the token above into the Add subscription window: Claude Code shows it only once.");

        return Task.FromResult(ExitCodes.Ok);
    }
}
