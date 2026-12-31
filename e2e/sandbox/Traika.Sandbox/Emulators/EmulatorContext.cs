using Microsoft.Extensions.Logging;
using Traika.Sandbox.Clients.Hub;
using Traika.Sandbox.Clients.Net;

namespace Traika.Sandbox.Emulators;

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
