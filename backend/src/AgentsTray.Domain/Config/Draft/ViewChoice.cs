using AgentsTray.Domain.Config;

namespace AgentsTray.Domain.Config.Draft;

/// <summary>How the card shows the subscriptions: <see cref="Mode" />, or by their number when it is null.</summary>
public sealed record ViewChoice(TileMode? Mode);