using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSetup.Abstractions;

/// <summary>
///     Runs a step's ssh to its end (<see cref="SshProcess.RunStreamingAsync" /> in the product; a scripted stand-in in
///     the tests, which have no server).
/// </summary>
public interface ISshRunner
{
    /// <param name="spec">The ssh command line.</param>
    /// <param name="input">Writes ssh's stdin (the password line and a script, or an archive); null for none.</param>
    /// <param name="onLine">Each line of stdout, in order, as it comes.</param>
    /// <param name="scrub">Applied to every stderr line before it is kept or logged.</param>
    Task<SshRun> RunAsync(ProcessStartSpec spec, Func<Stream, CancellationToken, Task>? input, Action<string> onLine,
        TimeSpan timeout, string label, Func<string, string> scrub, CancellationToken cancel);
}
