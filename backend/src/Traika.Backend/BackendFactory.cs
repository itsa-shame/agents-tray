using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Traika.Backend.Composition;

namespace Traika.Backend;

/// <summary>
///     Opens a backend: its parts registered (<see cref="BackendServices" />) and made once in one service provider,
///     which the backend owns and disposes. One backend per process. A server runs no backend: its part is
///     traika-server (Traika.ServerHost), over the same machine code (Traika.MachineHost).
/// </summary>
public static class BackendFactory
{
    public static LocalBackend Open(BackendOptions options, ILoggerFactory loggers)
    {
        var services = new ServiceCollection().AddBackend(options, loggers).BuildServiceProvider();
        return new LocalBackend(services);
    }
}
