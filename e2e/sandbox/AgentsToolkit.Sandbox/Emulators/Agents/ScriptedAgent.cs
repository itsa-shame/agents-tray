using System.ComponentModel;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Hub;
using AgentsToolkit.Sandbox.Services.Terminal;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Agents;

/// <summary>
///     The life every emulated agent shares: register with the hub, run the steps queued for it, then follow new ones
///     (long poll) until an <c>exit</c> step or the hub goes away; each step is reported <c>done</c> with its result.
///     Without a hub the agent stays an idle session until the process is stopped. The hub and the steps are traced at
///     Debug (the log file only: an agent's terminal shows what the real agent shows).
/// </summary>
public abstract class ScriptedAgent(HubClient hub, ILogger logger)
{
    protected HubClient Hub => hub;

    protected ILogger Logger => logger;

    protected int? ExitCode { get; set; }

    private const int HubFailuresToQuit = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    /// <summary>Registers <paramref name="description" /> and follows the script; returns the exit code asked for.</summary>
    /// <param name="typed">A session in a terminal: what is typed there goes into its input (<see cref="AgentInput" />).</param>
    protected async Task<int> FollowScriptAsync(JsonObject description, bool typed = true)
    {
        if (typed) new AgentInput(hub, logger).Start();
        var registration = await hub.RegisterAsync(description);
        if (!hub.Connected)
        {
            logger.LogDebug("No hub: an idle session until the process is stopped");
            await Task.Delay(Timeout.Infinite);
            return 0;
        }

        logger.LogDebug("Registered with the hub as {Id}; {Count} steps waiting", registration.Id,
            registration.Commands.Count);
        await RunStepsAsync(registration.Id, registration.Commands);
        var failures = 0;
        while (ExitCode is null && failures < HubFailuresToQuit)
            try
            {
                var commands = await hub.NextAsync(registration.Id, CancellationToken.None);
                failures = 0;
                await RunStepsAsync(registration.Id, commands);
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
            {
                // The hub is gone when the test ends: a few misses in a row end the session.
                failures++;
                logger.LogDebug(error, "The hub did not answer ({Failures} of {Limit})", failures, HubFailuresToQuit);
                await Task.Delay(RetryDelay);
            }

        if (ExitCode is null) logger.LogDebug("The hub is gone: the session ends");
        return ExitCode ?? 0;
    }

    /// <summary>Runs one step; what it learns goes into <paramref name="result" />. Unknown steps throw.</summary>
    protected abstract Task ExecuteAsync(AgentCommand command, JsonObject result);

    private async Task RunStepsAsync(string id, IReadOnlyList<AgentCommand> commands)
    {
        foreach (var command in commands)
        {
            if (ExitCode is not null) return;

            var result = new JsonObject { ["type"] = "done", ["command"] = command.Id, ["ok"] = true };
            try
            {
                logger.LogDebug("Step {Id}: {Type}", command.Id, command.Type);
                if (command.Type == "exit")
                    ExitCode = (int)(command.Long("code") ?? 0);
                else
                    await ExecuteAsync(command, result);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException
                                              or InvalidOperationException or OperationCanceledException
                                              or HttpRequestException or Win32Exception)
            {
                logger.LogDebug(error, "Step {Id} ({Type}) failed", command.Id, command.Type);
                result["ok"] = false;
                result["error"] = error.Message;
            }

            await hub.ReportAsync(id, result);
        }
    }
}
