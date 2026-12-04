using AgentsTray.Domain;
using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Entities.Settings;

/// <summary>
///     tile_looks: a subscription tile's look when it differs from the default. No foreign key to accounts: a look
///     outlives its subscription, as it did in config.json.
/// </summary>
internal sealed class TileLookEntity
{
    public required string AccountId { get; set; }

    public bool Hidden { get; set; }

    public string? Color { get; set; }

    /// <summary>The look; null for a bad subscription id. An unknown colour reads as none.</summary>
    public AccountTileLook? ToAccountTileLook()
    {
        return Ids.IsAccountId(AccountId)
            ? new AccountTileLook(AccountId, new TileLook(Hidden, TileColors.Parse(Color) ?? TileColor.None))
            : null;
    }

    public static TileLookEntity From(AccountTileLook look)
    {
        return new TileLookEntity
        {
            AccountId = look.AccountId,
            Hidden = look.Look.Hidden,
            Color = look.Look.Color == TileColor.None ? null : TileColors.Code(look.Look.Color)
        };
    }
}
