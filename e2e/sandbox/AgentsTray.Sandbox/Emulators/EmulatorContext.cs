using AgentsTray.Sandbox.Clients.Hub;
using AgentsTray.Sandbox.Clients.Net;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Sandbox.Emulators;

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
