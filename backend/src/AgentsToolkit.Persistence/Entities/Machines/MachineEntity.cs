using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Persistence.Entities.Machines;

/// <summary>
///     machines: a server agents can run on, in the order it was added by <see cref="Position" />. Only how to reach it
///     is kept (address, port, user, the identity file's path), never a key or a password. This computer has no row: it
///     always exists.
/// </summary>
internal sealed class MachineEntity : IPositionedEntity
{
    public required string MachineId { get; set; }

    public int Position { get; set; }

    public required string Name { get; set; }

    public required string Address { get; set; }

    public int Port { get; set; }

    public required string User { get; set; }

    public string? IdentityFile { get; set; }

    public string? KnownBuild { get; set; }

    /// <summary>
    ///     The server; null for an id that is not a server's, an empty or long name, or an endpoint that does not pass its
    ///     checks. A known build that is too long is forgotten.
    /// </summary>
    public Machine? ToMachine()
    {
        return MachineIds.IsServerId(MachineId) &&
               ValueChecks.Trimmed(Name, Machine.MaxNameLength) is { } name &&
               SshEndpoint.Checked(Address, Port, User, IdentityFile) is { } endpoint
            ? Machine.Server(MachineId, name, endpoint, ValueChecks.Trimmed(KnownBuild, Machine.MaxBuildLength))
            : null;
    }

    /// <summary>A server's row; a machine without an endpoint (this computer) is not one.</summary>
    public static MachineEntity From(Machine machine)
    {
        var endpoint = machine.Endpoint ??
                       throw new ArgumentException($"The machine {machine.Id} has no endpoint to store.", nameof(machine));
        return new MachineEntity
        {
            MachineId = machine.Id,
            Name = machine.Name,
            Address = endpoint.Address,
            Port = endpoint.Port,
            User = endpoint.User,
            IdentityFile = endpoint.IdentityFile,
            KnownBuild = machine.KnownBuild
        };
    }
}
