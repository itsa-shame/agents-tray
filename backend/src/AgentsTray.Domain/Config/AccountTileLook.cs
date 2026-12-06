namespace AgentsTray.Domain.Config;

/// <summary>A subscription tile's look by the subscription's id: one entry of <see cref="TileLooks" />.</summary>
public sealed record AccountTileLook(string AccountId, TileLook Look);
