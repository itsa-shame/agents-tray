namespace AgentsToolkit.Protocol.Models;

/// <summary>What a client says first: the protocol it speaks, who it is (for the backend's log) and its build.</summary>
public sealed record BackendHello(int Protocol, string Client, string? Build = null);
