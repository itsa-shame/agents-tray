using System.Reflection;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentsToolkit.MachineHost.Hosting;

/// <summary>
///     A server's methods found by reflection: every class of an assembly that is an <see cref="IRpcEndpoint" /> is
///     registered as one, made once with what its constructor asks of the services, and <see cref="RpcEndpoints" /> is
///     the table of them all. A method is added by writing its class; no list names it.
/// </summary>
public static class RpcEndpointServices
{
    /// <summary>Registers the endpoints <paramref name="assembly" /> declares, and the table over the registered ones.</summary>
    public static IServiceCollection AddRpcEndpoints(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in EndpointTypes(assembly))
            services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(IRpcEndpoint), type));

        services.TryAddSingleton(provider => new RpcEndpoints(provider.GetServices<IRpcEndpoint>()));
        return services;
    }

    /// <summary>
    ///     The endpoint classes of an assembly, by name: classes of their own (not nested in another) that can be made
    ///     (not abstract, not open generic).
    /// </summary>
    public static IReadOnlyList<Type> EndpointTypes(Assembly assembly)
    {
        return assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false, IsNested: false } &&
                           typeof(IRpcEndpoint).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();
    }
}
