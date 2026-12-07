using System.Reflection;
using AgentsTray.Protocol;

namespace AgentsTray.Linux.Codegen;

/// <summary>A parameter of a method: its name on the wire, its Python name and its type.</summary>
internal sealed record ApiParameter(string WireName, string PyName, WireType Type);

/// <summary>A method of an area: its protocol name, its parameters and its result (null: none).</summary>
internal sealed record ApiMethod(string PyName, string Constant, string Method, IReadOnlyList<ApiParameter> Parameters,
    WireType? Result);

/// <summary>One area of <see cref="IBackend" />: sessions, subscriptions, settings, installations, launch.</summary>
internal sealed record ApiArea(string PyClass, IReadOnlyList<ApiMethod> Methods);

/// <summary>
///     The protocol's methods as <see cref="IBackend" />'s interfaces declare them: <c>area.method</c>, the method's name
///     without <c>Async</c> in camelCase, its parameters by name (a cancellation token is not sent).
/// </summary>
internal static class ApiCatalog
{
    /// <summary>The <see cref="BackendProtocol" /> constants: name → value.</summary>
    public static IReadOnlyList<(string Name, object Value)> Constants()
    {
        return typeof(BackendProtocol).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (field.Name, field.GetRawConstantValue() ?? throw new InvalidOperationException(field.Name)))
            .ToList();
    }

    public static IReadOnlyList<ApiArea> Areas(WireCatalog wire)
    {
        var methodNames = Constants().Where(constant => constant.Value is string)
            .ToDictionary(constant => (string)constant.Value, constant => constant.Name);
        var areas = new List<ApiArea>();
        foreach (var area in typeof(IBackend).GetProperties())
        {
            if (!area.PropertyType.IsInterface || area.PropertyType.Namespace != "AgentsTray.Protocol.Api") continue;

            var prefix = Naming.Camel(area.Name);
            var methods = new List<ApiMethod>();
            foreach (var method in area.PropertyType.GetMethods().Where(method => !method.IsSpecialName))
            {
                var name = method.Name.EndsWith("Async", StringComparison.Ordinal) ? method.Name[..^5] : method.Name;
                var protocolName = $"{prefix}.{Naming.Camel(name)}";
                if (!methodNames.TryGetValue(protocolName, out var constant))
                    throw new InvalidOperationException($"{area.PropertyType.Name}.{method.Name}: no BackendProtocol " +
                                                        $"constant for {protocolName}");

                var parameters = method.GetParameters()
                    .Where(parameter => parameter.ParameterType != typeof(CancellationToken))
                    .Select(parameter => new ApiParameter(parameter.Name!, Naming.Snake(parameter.Name!),
                        wire.Of(parameter.ParameterType, wire.Nullability(parameter))))
                    .ToList();
                methods.Add(new ApiMethod(Naming.Snake(name), Naming.UpperSnake(constant), protocolName, parameters,
                    ResultOf(method, wire)));
            }

            areas.Add(new ApiArea(area.Name + "Api", methods));
        }

        return areas;
    }

    private static WireType? ResultOf(MethodInfo method, WireCatalog wire)
    {
        var returnType = method.ReturnType;
        if (returnType == typeof(Task)) return null;
        if (!returnType.IsGenericType || returnType.GetGenericTypeDefinition() != typeof(Task<>))
            throw new InvalidOperationException($"{method.DeclaringType?.Name}.{method.Name}: not a Task");

        var nullability = wire.Nullability(method.ReturnParameter);
        return wire.Of(returnType.GetGenericArguments()[0], nullability.GenericTypeArguments.FirstOrDefault());
    }
}
