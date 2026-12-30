using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Protocol.Tests.Json;

/// <summary>What a server could have of a computer's, and the answer (docs/protocol/samples.md).</summary>
internal static class ServerAccessSamples
{
    public static ServerAccessAnswer Answer { get; } = new(["docs"], true, false, true);

    public static ServerAccessOffer Offer { get; } = new("build-box",
        [new OfferedServer("docs", false), new OfferedServer("tracker", true)], 4, true, true, Answer);
}
