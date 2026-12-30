using AgentsToolkit.Sandbox.Clients.Hub;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Emulators;
using AgentsToolkit.Sandbox.Logging;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox;

/// <summary>
///     Plays the program its file is named after (<see cref="EmulatorRoles" />): sets up the loggers that carry its output
///     (<see cref="EmulatorLogging" />), the hub and the hub's copy of the internet, runs it and returns its exit code.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var path = Environment.ProcessPath ?? "";
        var role = EmulatorRoles.OfPath(path);
        using var logs = EmulatorLogging.Create(role?.Name ?? "unknown", EmulatorLogging.LogFolder(), Console.Out,
            Console.Error);
        var logger = logs.CreateLogger(typeof(Program));
        if (role is null)
        {
            logger.LogError("sandbox-emulator: no role for '{Name}'; copy it as {Roles}.",
                Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), EmulatorRoles.Names);
            return ExitCodes.UnknownRole;
        }

        using var hub = HubClient.FromEnvironment();
        using var cloud = Cloud.FromEnvironment();
        logger.LogDebug("{Role} started (pid {Pid}): {Path}", role.Name, Environment.ProcessId, path);
        try
        {
            // What a tool is given on its input is UTF-8, as the real tools read it, whatever the console's code page.
            Console.InputEncoding = new System.Text.UTF8Encoding(false);
            var exitCode = await role.Create(new EmulatorContext(args, Console.In, logs, hub, cloud)).RunAsync();
            logger.LogDebug("{Role} (pid {Pid}) exits with {ExitCode}", role.Name, Environment.ProcessId, exitCode);
            return exitCode;
        }
        catch (Exception error)
        {
            // Written before the runtime reports the crash: an unhandled exception skips the disposal above.
            logger.LogDebug(error, "{Role} (pid {Pid}) failed", role.Name, Environment.ProcessId);
            throw;
        }
    }
}
