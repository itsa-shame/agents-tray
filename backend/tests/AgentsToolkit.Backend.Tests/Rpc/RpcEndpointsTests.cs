using System.Text.Json;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.MachineHost.Hosting;
using AgentsToolkit.MachineHost.Rpc;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Rpc;

/// <summary>
///     A server's methods as endpoint classes: the table over them, and their discovery by reflection in the backend's
///     and the machine host's assemblies.
/// </summary>
public class RpcEndpointsTests
{
    private static readonly RpcParams NoParameters = new(JsonDocument.Parse("{}").RootElement);

    [Fact]
    public async Task A_request_is_answered_by_the_endpoint_of_its_name()
    {
        var endpoints = new RpcEndpoints([new Fixed("test.word", "plain"), new Silent("test.nothing")]);

        var word = await endpoints.HandleAsync("test.word", NoParameters, CancellationToken.None);
        var nothing = await endpoints.HandleAsync("test.nothing", NoParameters, CancellationToken.None);

        Assert.Equal("plain", word?.GetString());
        Assert.Null(nothing);
        Assert.Equal(["test.nothing", "test.word"], endpoints.Names.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_name_no_endpoint_has_is_an_unknown_method()
    {
        var endpoints = new RpcEndpoints([new Fixed("test.word", "plain")]);

        var refused = Assert.Throws<RpcException>(() =>
        {
            _ = endpoints.HandleAsync("test.other", NoParameters, CancellationToken.None);
        });

        Assert.Equal(RpcErrorCodes.MethodNotFound, refused.Code);
    }

    [Fact]
    public void Two_endpoints_of_one_name_stop_the_server_and_are_named()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new RpcEndpoints([new Fixed("test.word", "one"), new Silent("test.word")]));

        Assert.Contains("test.word", error.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Fixed), error.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Silent), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_scan_registers_each_endpoint_class_once_however_often_it_runs()
    {
        var services = new ServiceCollection()
            .AddSingleton("a word")
            .AddRpcEndpoints(typeof(RpcEndpointsTests).Assembly)
            .AddRpcEndpoints(typeof(RpcEndpointsTests).Assembly);
        using var provider = services.BuildServiceProvider();

        var found = provider.GetServices<IRpcEndpoint>().Select(endpoint => endpoint.GetType()).ToList();

        // An endpoint is a class of its own: the test endpoints nested in this class are not found.
        Assert.Equal([typeof(ScannedEndpoint)], found);
        Assert.Equal(["test.scanned"], provider.GetRequiredService<RpcEndpoints>().Names);
    }

    [Fact]
    public async Task Every_endpoint_class_of_the_backend_and_of_the_machine_host_is_served_under_a_name_of_its_own()
    {
        var backendTypes = RpcEndpointServices.EndpointTypes(typeof(LocalBackend).Assembly);
        var machineTypes = RpcEndpointServices.EndpointTypes(typeof(MachineEndpoints).Assembly);
        await using var backend = BackendFactory.Open(new BackendOptions(Host.Current, "cli", true),
            NullLoggerFactory.Instance);

        Assert.Equal(backendTypes.Count, backend.Endpoints.Names.Count);
        Assert.Equal(machineTypes.Count, MachineEndpoints.Of(backend.LocalMachine).Names.Count);
        Assert.All(backendTypes.Concat(machineTypes), type =>
        {
            Assert.EndsWith("Endpoint", type.Name, StringComparison.Ordinal);
            Assert.True(type.IsSealed, type.Name);
        });
        // A machine's endpoints carry the protocol's prefix, as their methods do on the wire.
        Assert.All(machineTypes, type => Assert.StartsWith("Machine", type.Name, StringComparison.Ordinal));
    }

    private sealed class Fixed(string method, string word) : RpcEndpoint<string>
    {
        public override string Method => method;

        protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
        {
            return Task.FromResult(word);
        }
    }

    private sealed class Silent(string method) : RpcEndpoint
    {
        public override string Method => method;

        protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
        {
            return Task.CompletedTask;
        }
    }
}
