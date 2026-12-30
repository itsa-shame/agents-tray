namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>Why an <c>ssh</c> did not get through, and what it said last (for the user; ssh prints no secrets).</summary>
public sealed record SshFailure(SshFailureKind Kind, string Detail);
