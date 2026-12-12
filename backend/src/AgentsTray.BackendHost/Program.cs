using AgentsTray.Backend;
using AgentsTray.BackendHost;
using AgentsTray.Backend.Rpc;
using AgentsTray.Core.IO;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Protocol;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

// The backend process: the lock of its folder, the backend, its channel, until no client is left or one asks it to go.
// With --server (docs/protocol/relay.md): its data folder 0700 before anything is written there, OpenSSL checked, the
// database opened before the channel, and a clean stop on SIGTERM.
var options = HostOptions.Parse(args);
var mode = options.Server ? BackendMode.Server : BackendMode.Desktop;
var paths = AppPaths.Default();
try
{
    if (mode == BackendMode.Server) PrivateFolder.Ensure(paths.DataDir);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    // No log yet: it would be written into the folder that could not be made private.
    await Console.Error.WriteLineAsync($"agents-tray-backend: the data folder {paths.DataDir}: {error.Message}");
    return 1;
}

using var serilog = AppLogging.Create(paths.LogDir, "backend");
using var loggers = new SerilogLoggerFactory(serilog);
var logger = loggers.CreateLogger("AgentsTray.BackendHost");
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
    logger.LogError(e.ExceptionObject as Exception, "backend: unhandled exception");
TaskScheduler.UnobservedTaskException += (_, e) =>
{
    logger.LogError(e.Exception, "backend: unobserved task exception");
    e.SetObserved();
};

var folder = options.InstanceDir ?? Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder);
using var instance = BackendLock.TryAcquire(folder);
if (instance is null)
{
    logger.LogInformation("backend: another one runs for {Folder}", folder);
    return 0;
}

var hasOpenSsl = mode == BackendMode.Desktop || OpenSsl.IsAvailable(Host.Current);
if (!hasOpenSsl) logger.LogError("backend: {Problem}", OpenSsl.MissingMessage);

// A server's agents are the ones the tray installed into ~/.local/bin: first on PATH for every scan and process here.
if (mode == BackendMode.Server)
    Environment.SetEnvironmentVariable("PATH",
        ServerLayout.PathWithBin(Host.HomeDirectory(), Environment.GetEnvironmentVariable("PATH")));

var cli = options.CliPath ?? ServerCli(mode) ?? Path.Combine(AppContext.BaseDirectory,
    Host.Current == HostOs.Windows ? "agents-tray-cli.exe" : "agents-tray-cli");
var backendOptions = new BackendOptions(Host.Current, cli, options.Demo)
    { Mode = mode, HasOpenSsl = hasOpenSsl, InstanceDir = folder };
// A server opens its database before its channel: a client then never meets a backend that cannot answer yet.
var backend = mode == BackendMode.Server ? BackendFactory.Open(backendOptions, loggers) : null;

ILocalListener listener;
try
{
    listener = LocalTransports.For(folder, BackendProtocol.SocketName).Listen();
}
catch (IOException error)
{
    logger.LogError(error, "backend: could not open its channel");
    return 1;
}

backend ??= BackendFactory.Open(backendOptions, loggers);
logger.LogInformation("backend: started for {Folder} (pid {Pid}{Mode}{Demo})", folder, Environment.ProcessId,
    mode == BackendMode.Server ? ", server mode" : "", options.Demo ? ", made-up data" : "");
if (!options.Demo) backend.Start();

using var signals = mode == BackendMode.Server ? new StopSignals() : null;
var server = new BackendServer(backend, listener, loggers.CreateLogger<BackendServer>());
var serving = server.RunAsync();
var reason = await BackendLifetime.WaitAsync(server, signals?.Token ?? CancellationToken.None);
logger.LogInformation("backend: exiting ({Reason})", reason);
await server.DisposeAsync();
await serving;
await backend.DisposeAsync();
return 0;

// A server's CLI by the path that survives an update (current), which its status lines and terminals name.
static string? ServerCli(BackendMode mode)
{
    var current = Path.Combine(Host.HomeDirectory(), ServerLayout.Cli);
    return mode == BackendMode.Server && File.Exists(current) ? current : null;
}
