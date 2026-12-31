using Traika.Domain.Config.Machines;

namespace Traika.Domain.Machines;

/// <summary>The stored servers changed (<c>machines.changed</c>): the machines as <c>machines.list</c> gives them now.</summary>
public sealed record MachinesChange(IReadOnlyList<Machine> Machines);
