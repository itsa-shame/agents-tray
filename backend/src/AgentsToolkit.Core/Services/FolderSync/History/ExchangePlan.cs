using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.History;

/// <summary>
///     What one exchange does (<see cref="RefExchange.Plan" />): the moves of each side, the refs changed on both (left as
///     they are), and the base the exchange leaves when every move succeeds.
/// </summary>
/// <param name="ToServer">The server's refs to move to this computer's values.</param>
/// <param name="ToLocal">This computer's refs to move to the server's values.</param>
/// <param name="Diverged">Refs changed on both sides to different values: a problem, nothing moves.</param>
/// <param name="Base">The values the two sides agree on after the moves.</param>
public sealed record ExchangePlan(
    IReadOnlyList<RefMove> ToServer,
    IReadOnlyList<RefMove> ToLocal,
    IReadOnlyList<DivergedRef> Diverged,
    IReadOnlyDictionary<string, string> Base)
{
    public bool IsEmpty => ToServer.Count == 0 && ToLocal.Count == 0;
}
