namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     The backend's answer to <see cref="BackendHello" />: its protocol, its build (<see cref="BackendBuild" />), what it
///     is, and its state now.
/// </summary>
public sealed record BackendWelcome(int Protocol, BackendInfo Info, PublishedState State, string? Build = null);
