using AgentsToolkit.Backend;
using AgentsToolkit.BackendHost;
using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Core.Logging;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.MachineHost.Hosting;
using AgentsToolkit.Protocol;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

// The backend process: the lock of its folder, the backend, its channel, until no client is left or one asks it to go.
// A server runs agents-toolkit-server instead (AgentsToolkit.ServerHost, docs/protocol/relay.md).
var options = HostOptions.Parse(args);
var paths = AppPaths.Default();

using var serilog = AppLogging.Create(paths.LogDir, "backend");
using var loggers = new SerilogLoggerFactory(serilog);
var logger = loggers.CreateLogger("AgentsToolkit.BackendHost");
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
    logger.LogError(e.ExceptionObject as Exception, "backend: unhandled exception");
TaskScheduler.UnobservedTaskException += (_, e) =>
{
    logger.LogError(e.Exception, "backend: unobserved task exception");
    e.SetObserved();
};

var folder = options.InstanceDir ?? Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder);
using var instance = InstanceLock.TryAcquire(folder);
if (instance is null)
{
    logger.LogInformation("backend: another one runs for {Folder}", folder);
    return 0;
}

var cli = options.CliPath ?? Path.Combine(AppContext.BaseDirectory,
    Host.Current == HostOs.Windows ? "agents-toolkit-cli.exe" : "agents-toolkit-cli");
var backendOptions = new BackendOptions(Host.Current, cli, options.Demo) { InstanceDir = folder };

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

var backend = BackendFactory.Open(backendOptions, loggers);
logger.LogInformation("backend: started for {Folder} (pid {Pid}{Demo})", folder, Environment.ProcessId,
    options.Demo ? ", made-up data" : "");
if (!options.Demo) backend.Start();

var server = new BackendServer(backend, listener, loggers.CreateLogger<BackendServer>());
var serving = server.RunAsync();
var reason = await BackendLifetime.WaitAsync(server, CancellationToken.None);
logger.LogInformation("backend: exiting ({Reason})", reason);
await server.DisposeAsync();
await serving;
await backend.DisposeAsync();
return 0;
