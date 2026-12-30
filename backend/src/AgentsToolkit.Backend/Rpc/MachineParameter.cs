using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Rpc;

/// <summary>The parameter by which a call of the client's protocol names its machine.</summary>
internal static class MachineParameter
{
    private const string Name = "machineId";

    /// <summary>The machine a call names: its optional <c>machineId</c>; absent or null = this computer.</summary>
    public static string? Of(RpcParams parameters)
    {
        return parameters.Optional<string>(Name);
    }
}
