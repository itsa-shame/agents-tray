namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>An <c>ssh</c> that could not be started or did not get through, with the reason as a <see cref="SshFailure" />.</summary>
public sealed class SshException(SshFailure failure, Exception? inner = null) : Exception(failure.Detail, inner)
{
    public SshFailure Failure { get; } = failure;
}
