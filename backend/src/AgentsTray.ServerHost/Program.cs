using AgentsTray.Core.IO;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.MachineHost;
using AgentsTray.MachineHost.Hosting;
using AgentsTray.MachineHost.Launch;
using AgentsTray.MachineHost.Rpc;
using AgentsTray.MachineHost.Runners;
using AgentsTray.Protocol;
using AgentsTray.ServerHost;
using AgentsTray.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

// The server part's process (docs/protocol/relay.md): its data folder 0700 before anything is written there, the lock
// of its folder, OpenSSL checked, the database opened before the channel, then the machine protocol on the channel
// until no backend and no runner is left, with a clean stop on SIGTERM.
var options = ServerOptions.Parse(args);
var paths = AppPaths.Default();
try
{
    PrivateFolder.Ensure(paths.DataDir);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    // No log yet: it would be written into the folder that could not be made private.
    await Console.Error.WriteLineAsync($"{ServerLayout.ServerName}: the data folder {paths.DataDir}: {error.Message}");
    return 1;
}

using var serilog = AppLogging.Create(paths.LogDir, "server");
using var loggers = new SerilogLoggerFactory(serilog);
var logger = loggers.CreateLogger("AgentsTray.ServerHost");
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
    logger.LogError(e.ExceptionObject as Exception, "server: unhandled exception");
TaskScheduler.UnobservedTaskException += (_, e) =>
{
    logger.LogError(e.Exception, "server: unobserved task exception");
    e.SetObserved();
};

var folder = options.InstanceDir ?? Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder);
using var instance = InstanceLock.TryAcquire(folder);
if (instance is null)
{
    logger.LogInformation("server: another one runs for {Folder}", folder);
    return 0;
}

var hasOpenSsl = OpenSsl.IsAvailable(Host.Current);
if (!hasOpenSsl) logger.LogError("server: {Problem}", OpenSsl.MissingMessage);

// A server's agents are the ones the tray installed into ~/.local/bin: first on PATH for every scan and process here.
Environment.SetEnvironmentVariable("PATH",
    ServerLayout.PathWithBin(Host.HomeDirectory(), Environment.GetEnvironmentVariable("PATH")));

// The database before the channel: a backend then never meets a server part that cannot answer yet.
await using var services = ServerPart.Services(Host.Current, options.CliPath ?? InstalledCli(), hasOpenSsl, loggers);
var machine = services.GetRequiredService<IMachineHost>();

ILocalListener listener;
try
{
    listener = LocalTransports.For(folder, BackendProtocol.SocketName).Listen();
}
catch (IOException error)
{
    logger.LogError(error, "server: could not open its channel");
    return 1;
}

logger.LogInformation("server: started for {Folder} (pid {Pid})", folder, Environment.ProcessId);
services.GetRequiredService<ServerPart>().Start();

using var signals = new StopSignals();
var server = new MachineServer(machine, services.GetRequiredService<RunnerRegistry>(),
    services.GetRequiredService<RunnerActions>(), listener, loggers.CreateLogger<MachineServer>(),
    services.GetRequiredService<OpenedSessions>());
var headless = services.GetRequiredService<HeadlessRuns>();
var serving = server.RunAsync();
var never = new TaskCompletionSource().Task;
var reason = await IdleLifetime.WaitAsync(IdleSince, () => server.HadCompany, never,
    "no backend and no runner", signals.Token);
logger.LogInformation("server: exiting ({Reason})", reason);
await server.DisposeAsync();
await serving;
return 0;

// Idle once the company went and the last headless run ended.
DateTime? IdleSince()
{
    if (server.IdleSince is not { } company || headless.IdleSince is not { } work) return null;

    return work > company ? work : company;
}

// The CLI by the path that survives an update (current), which status lines and terminals name; else the one beside.
static string InstalledCli()
{
    var current = Path.Combine(Host.HomeDirectory(), ServerLayout.Cli);
    return File.Exists(current) ? current : Path.Combine(AppContext.BaseDirectory, "agents-tray-cli");
}
