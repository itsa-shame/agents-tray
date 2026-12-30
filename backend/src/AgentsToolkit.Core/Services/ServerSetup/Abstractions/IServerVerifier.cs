using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Abstractions;

/// <summary>
///     The setup's last check (docs/remote-agents/PLAN.md, Setting a machine up, step 6): the service user's key login,
///     <c>relay</c> and <c>hello</c> with the build check, as every later connection will make them. The backend fills
///     it with its server connector.
/// </summary>
public interface IServerVerifier
{
    /// <summary>The build the server's backend answered with (this tray's).</summary>
    /// <exception cref="Failures.SetupFailedException">It did not answer, or answered with another build.</exception>
    Task<string> VerifyAsync(Machine server, CancellationToken cancel);
}
