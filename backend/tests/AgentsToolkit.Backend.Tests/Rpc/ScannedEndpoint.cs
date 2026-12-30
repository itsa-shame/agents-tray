using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Tests.Rpc;

/// <summary>An endpoint for the scan to find in this assembly: made with a service, like the backend's.</summary>
internal sealed class ScannedEndpoint(string word) : RpcEndpoint<string>
{
    public override string Method => "test.scanned";

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return Task.FromResult(word);
    }
}
