namespace AgentsToolkit.Protocol.Models;

/// <summary>What a backend says first to a machine it reaches: the machine protocol it speaks and its build (for the log).</summary>
public sealed record MachineHello(int Protocol, string Build);
