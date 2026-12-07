using System.Reflection;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using AgentsTray.SwiftGen.Model;
using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Walking;

/// <summary>
///     Reads the API the way the C# client calls it: one area per <see cref="IBackend" /> property, a method per
///     interface method, named <c>area.method</c> (the method's name without <c>Async</c>, camelCase), its parameters by
///     their C# names (a cancellation token is not one); plus the connection's own calls and the notifications. Every name
///     must be one of <see cref="BackendProtocol" />'s, so a rename on either side fails the generator.
/// </summary>
public static class ApiWalker
{
    public static ProtocolModel Walk()
    {
        var types = new TypeWalker();
        var constants = MethodNames();
        var byValue = constants.ToDictionary(constant => constant.Value, constant => constant.Name, StringComparer.Ordinal);

        var connection = new ApiArea("connection", "Connection", typeof(BackendProtocol),
        [
            new ApiMethod(BackendProtocol.Hello, ConstantFor(byValue, BackendProtocol.Hello), "hello",
                [new ApiParameter("hello", "", types.Map(typeof(BackendHello), null))],
                types.Map(typeof(BackendWelcome), null)),
            new ApiMethod(BackendProtocol.Exit, ConstantFor(byValue, BackendProtocol.Exit), "exit", [], null)
        ]);
        var areas = typeof(IBackend).GetProperties()
            .Where(property => property.PropertyType.IsInterface && property.PropertyType != typeof(IBackendState))
            .Select(property => AreaOf(property, types, byValue))
            .Prepend(connection)
            .ToList();

        var notifications = new List<ApiNotification>
        {
            new(BackendProtocol.StateChanged, ConstantFor(byValue, BackendProtocol.StateChanged),
                types.Map(typeof(PublishedState), null)),
            new(BackendProtocol.ScriptFailed, ConstantFor(byValue, BackendProtocol.ScriptFailed),
                types.Map(typeof(ScriptFailure), null))
        };

        return new ProtocolModel(BackendProtocol.Version, BackendProtocol.InstanceFolder, BackendProtocol.SocketName,
            constants, types.Declarations, areas, notifications);
    }

    /// <summary>Every method name <see cref="BackendProtocol" /> declares (its string constants but the folder and socket).</summary>
    private static IReadOnlyList<(string Name, string Value)> MethodNames()
    {
        return typeof(BackendProtocol).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(string))
            .Where(field => field.Name is not (nameof(BackendProtocol.InstanceFolder) or nameof(BackendProtocol.SocketName)))
            .Select(field => (SwiftNames.Camel(field.Name), (string)field.GetRawConstantValue()!))
            .ToList();
    }

    private static ApiArea AreaOf(PropertyInfo property, TypeWalker types, IReadOnlyDictionary<string, string> byValue)
    {
        var area = SwiftNames.Camel(property.Name);
        var api = property.PropertyType;
        var methods = api.GetMethods()
            .Where(method => !method.IsSpecialName)
            .OrderBy(method => method.MetadataToken)
            .Select(method => MethodOf(area, method, types, byValue))
            .ToList();
        return new ApiArea(area, property.Name, api, methods);
    }

    private static ApiMethod MethodOf(string area, MethodInfo method, TypeWalker types,
        IReadOnlyDictionary<string, string> byValue)
    {
        var name = SwiftNames.Camel(method.Name.EndsWith("Async", StringComparison.Ordinal)
            ? method.Name[..^"Async".Length]
            : method.Name);
        var wire = area + "." + name;
        var parameters = method.GetParameters()
            .Where(parameter => parameter.ParameterType != typeof(CancellationToken))
            .Select(parameter => new ApiParameter(SwiftNames.Member(parameter.Name!), parameter.Name!,
                types.MapParameter(parameter)))
            .ToList();
        return new ApiMethod(wire, ConstantFor(byValue, wire), SwiftNames.Member(name), parameters,
            ResultOf(method, types));
    }

    /// <summary>A <c>Task</c>'s result: none for a plain task, else the task's argument with its nullability.</summary>
    private static SwiftType? ResultOf(MethodInfo method, TypeWalker types)
    {
        var returns = method.ReturnType;
        if (returns == typeof(Task)) return null;
        if (!returns.IsGenericType || returns.GetGenericTypeDefinition() != typeof(Task<>))
            throw new InvalidOperationException($"{method.DeclaringType?.Name}.{method.Name}: not asynchronous.");

        var nullability = new NullabilityInfoContext().Create(method.ReturnParameter);
        return types.Map(returns.GetGenericArguments()[0], nullability.GenericTypeArguments.FirstOrDefault());
    }

    private static string ConstantFor(IReadOnlyDictionary<string, string> byValue, string wire)
    {
        return byValue.TryGetValue(wire, out var constant)
            ? constant
            : throw new InvalidOperationException($"{wire}: BackendProtocol has no such method name.");
    }
}
