using System.ComponentModel;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Runs in the terminal the Installations page opens for an agent that is not installed: installs it with the method
///     picked there, by that method's own documented command (<see cref="InstallPlans" />; shown before it runs, its
///     questions and progress in sight), then scans for the agent and says what it found. The tools are looked up again
///     here, in the terminal's own environment. Waits for Enter at the end.
/// </summary>
internal sealed class InstallCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "install";

    public override string Usage =>
        """
        install --agent claude|codex|antigravity --method native|standalone|script|npm|homebrew|winget
            Installs the agent with one of its documented methods (the command is shown before it runs); waits for
            Enter at the end.
        """;

    public override CommandWindow Window => CommandWindow.ToolWindow;

    protected override IReadOnlyCollection<string> Options => ["--agent", "--method"];

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var agent = arguments.Agent();
        var method = InstallPlans.Parse(arguments.Required("--method"))
                     ?? throw arguments.BadValue("--method",
                         $"one of {string.Join("|", InstallPlans.Methods(agents.Find(agent).Installation, Host.Current).Select(InstallPlans.Code))}");

        using var http = new HttpText();
        var installations = InstallationFor(paths, agents, http, logger);
        var name = AgentKinds.DisplayName(agent);
        logger.LogInformation("Agents Toolkit: installing {Agent} ({Method})", name,
            InstallMethodNames.Of(method));

        var plan = installations.PlanInstall(agent, method);
        // Without a command nothing runs, so there is nothing new to look for either.
        var run = plan as SwitchPlan.Run ?? throw new CommandFailure(WhyNot(plan));

        int code;
        try
        {
            code = RunVisibly(run, logger);
        }
        catch (Exception failure) when (failure is Win32Exception or IOException or InvalidOperationException)
        {
            throw new CommandFailure(failure.Message, cause: failure);
        }

        var found = installations.Scan(agent).Default;
        if (found is not null)
        {
            logger.LogInformation("Done: {Agent} {Version} at {Path}. The tray shows it within a minute.", name,
                found.Version ?? "?", found.Executable);
        }
        else
        {
            logger.LogWarning(
                "No install of {Agent} was found yet. If the installer asked to open a new terminal or to add a folder to PATH, do that; the tray looks again by itself.",
                name);
        }

        return Task.FromResult(code);
    }

    private static string WhyNot(SwitchPlan plan)
    {
        return plan switch
        {
            SwitchPlan.Unsupported { Reason: SwitchBlock.ToolMissing } missing =>
                $"{missing.Tool} was not found on PATH.",
            _ => "This method is not offered for this agent on this system."
        };
    }
}
