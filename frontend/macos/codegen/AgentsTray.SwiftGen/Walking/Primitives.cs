namespace AgentsTray.SwiftGen.Walking;

/// <summary>
///     The C# values System.Text.Json writes as JSON scalars, and the Swift type each reads into. Dates read through the
///     client's own date strategy (System.Text.Json writes up to seven fractional digits and an offset), a TimeSpan
///     through the client's <c>TimeSpan</c> (the "c" format).
/// </summary>
public static class Primitives
{
    private static readonly Dictionary<Type, string> Map = new()
    {
        [typeof(string)] = "String",
        [typeof(char)] = "String",
        [typeof(bool)] = "Bool",
        [typeof(byte)] = "Int",
        [typeof(sbyte)] = "Int",
        [typeof(short)] = "Int",
        [typeof(ushort)] = "Int",
        [typeof(int)] = "Int",
        [typeof(uint)] = "Int",
        [typeof(long)] = "Int",
        [typeof(ulong)] = "UInt64",
        [typeof(float)] = "Double",
        [typeof(double)] = "Double",
        [typeof(decimal)] = "Double",
        [typeof(DateTimeOffset)] = "Date",
        [typeof(DateTime)] = "Date",
        [typeof(TimeSpan)] = "TimeSpan",
        [typeof(Guid)] = "String",
        [typeof(Uri)] = "String"
    };

    public static string? Swift(Type type)
    {
        return Map.GetValueOrDefault(type);
    }
}
