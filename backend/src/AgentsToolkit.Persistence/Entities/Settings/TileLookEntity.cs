using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Machines;

namespace AgentsToolkit.Persistence.Entities.Settings;

/// <summary>
///     tile_looks: a subscription tile's look when it differs from the default, by machine and subscription (a server's
///     tile looks as the local user chose too). No foreign key to accounts: a look outlives its subscription, as it did in
///     config.json.
/// </summary>
internal sealed class TileLookEntity
{
    public string MachineId { get; set; } = Domain.Config.Machines.MachineIds.Local;

    public required string AccountId { get; set; }

    public bool Hidden { get; set; }

    public string? Color { get; set; }

    /// <summary>The look; null for a bad machine or subscription id. An unknown colour reads as none.</summary>
    public AccountTileLook? ToAccountTileLook()
    {
        return Ids.IsAccountId(AccountId) && MachineColumn.TryRead(MachineId, out var machine)
            ? new AccountTileLook(AccountId, new TileLook(Hidden, TileColors.Parse(Color) ?? TileColor.None))
                { MachineId = machine }
            : null;
    }

    public static TileLookEntity From(AccountTileLook look)
    {
        return new TileLookEntity
        {
            MachineId = MachineColumn.Of(look.MachineId),
            AccountId = look.AccountId,
            Hidden = look.Look.Hidden,
            Color = look.Look.Color == TileColor.None ? null : TileColors.Code(look.Look.Color)
        };
    }
}
