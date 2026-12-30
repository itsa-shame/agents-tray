using AgentsToolkit.Sandbox.Clients.Hub;
using AgentsToolkit.Sandbox.Clients.Net;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators;

/// <summary>
///     What a run of a played program gets from <see cref="Program" />, which owns and disposes it: the command line, the
///     input, the loggers (the output), the hub and the hub's copy of the internet.
/// </summary>
public sealed record EmulatorContext(
    IReadOnlyList<string> Args,
    TextReader Input,
    ILoggerFactory Logs,
    HubClient Hub,
    Cloud Cloud);
