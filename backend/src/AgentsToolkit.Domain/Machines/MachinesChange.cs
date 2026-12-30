using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Machines;

/// <summary>The stored servers changed (<c>machines.changed</c>): the machines as <c>machines.list</c> gives them now.</summary>
public sealed record MachinesChange(IReadOnlyList<Machine> Machines);
