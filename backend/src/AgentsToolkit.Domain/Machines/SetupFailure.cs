namespace AgentsToolkit.Domain.Machines;

/// <summary>Why a host-key read, a probe or a run failed.</summary>
/// <param name="Detail">The raw text behind it (ssh's or the server's last lines, scrubbed of the password); never prose.</param>
public sealed record SetupFailure(SetupFailureReason Reason, string Detail)
{
    /// <summary>The step it failed in; null outside a run's steps.</summary>
    public SetupStep? Step { get; init; }
}
