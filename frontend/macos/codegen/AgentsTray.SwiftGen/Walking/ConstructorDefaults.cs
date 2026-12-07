using System.Globalization;
using System.Reflection;
using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Walking;

/// <summary>
///     The defaults of a record's primary constructor (<c>SessionsQuery(bool Detailed, int RecentSessions = 5)</c>) as
///     Swift literals, by the property's wire name, so the Swift initializer can leave out what C# callers leave out.
///     Only values Swift spells as they are: booleans, numbers, strings, enum members, null.
/// </summary>
public static class ConstructorDefaults
{
    public static IReadOnlyDictionary<string, string> Of(Type type)
    {
        var constructor = type.GetConstructors().MaxBy(candidate => candidate.GetParameters().Length);
        if (constructor is null) return new Dictionary<string, string>();

        var defaults = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in constructor.GetParameters().Where(parameter => parameter.HasDefaultValue))
        {
            var literal = Literal(parameter);
            if (literal is not null) defaults[SwiftNames.Camel(parameter.Name!)] = literal;
        }

        return defaults;
    }

    private static string? Literal(ParameterInfo parameter)
    {
        var value = parameter.DefaultValue;
        var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        return value switch
        {
            null => "nil",
            bool flag => flag ? "true" : "false",
            string text => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"",
            _ when type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), false) =>
                "." + SwiftNames.Member(SwiftNames.Camel(Enum.GetName(type, value) ?? "")),
            int or long or short or byte => Convert.ToString(value, CultureInfo.InvariantCulture),
            double or float or decimal => Convert.ToString(value, CultureInfo.InvariantCulture),
            _ => null
        };
    }
}
