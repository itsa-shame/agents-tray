namespace AgentsToolkit.Protocol.Models;

/// <summary>The backend's answer to <see cref="RunnerAttach" />: the runner protocol it speaks and its own process.</summary>
public sealed record RunnerWelcome(int Protocol, int BackendPid);
