namespace AgentsToolkit.Protocol.Models;

/// <summary>A machine's answer to <see cref="MachineHello" />: its protocol, its build and its published state now.</summary>
public sealed record MachineWelcome(int Protocol, string Build, MachineState State);
