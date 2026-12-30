using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>A step's ssh as a real process (<see cref="SshProcess.RunStreamingAsync" />).</summary>
/// <param name="environment">Variables added to every step's ssh (the tests' scratch home for the askpass CLI); empty in the product.</param>
public sealed class SshProcessRunner(ILogger logger, IReadOnlyDictionary<string, string?> environment) : ISshRunner
{
    public Task<SshRun> RunAsync(ProcessStartSpec spec, Func<Stream, CancellationToken, Task>? input,
        Action<string> onLine, TimeSpan timeout, string label, Func<string, string> scrub, CancellationToken cancel)
    {
        return SshProcess.RunStreamingAsync(With(spec), input, onLine, timeout, label, logger, scrub, cancel);
    }

    private ProcessStartSpec With(ProcessStartSpec spec)
    {
        if (environment.Count == 0) return spec;

        var merged = new Dictionary<string, string?>(spec.Environment, StringComparer.Ordinal);
        foreach (var (name, value) in environment) merged[name] = value;
        return spec with { Environment = merged };
    }
}
