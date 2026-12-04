using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Services.Settings.Models;

/// <summary>How the card shows the subscriptions: <see cref="Mode" />, or by their number when it is null.</summary>
public sealed record ViewChoice(TileMode? Mode);