using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AgentsTray.Protocol.Json;

namespace AgentsTray.Linux.Codegen;

/// <summary>A type as it goes over the wire, written as a Python annotation and a codec expression.</summary>
internal sealed record WireType(string Annotation, string Codec);

/// <summary>One field of an object: its Python name, its name on the wire and its type.</summary>
internal sealed record WireField(string PyName, string WireName, WireType Type, bool Optional);

/// <summary>An object the protocol carries: a record of Domain or Protocol, or one case of a closed hierarchy.</summary>
internal sealed record WireObject(string PyName, Type Type, IReadOnlyList<WireField> Fields, string? Summary);

/// <summary>A closed hierarchy: its cases, each with its "kind".</summary>
internal sealed record WireUnion(string PyName, IReadOnlyList<(string Kind, string Case)> Cases);

/// <summary>An enum: its members with their wire names; a [Flags] enum with their values.</summary>
internal sealed record WireEnum(string PyName, bool Flags, IReadOnlyList<(string Member, string Wire, long Value)> Members);

/// <summary>
///     Every type reachable from the roots, read through <see cref="ProtocolJson.Options" />' contracts, so the names,
///     the left-out properties, the enums, Domain's wire collections (<see cref="DomainWire" />) and the "kind" of the
///     closed hierarchies (<see cref="DomainPolymorphism" />) are the backend's own.
/// </summary>
internal sealed class WireCatalog
{
    public IReadOnlyList<WireEnum> Enums => _enums;

    public IReadOnlyList<WireObject> Objects => _objects;

    public IReadOnlyList<WireUnion> Unions => _unions;

    private readonly HashSet<Type> _added = [];
    private readonly List<WireEnum> _enums = [];
    private readonly NullabilityInfoContext _nullability = new();
    private readonly List<WireObject> _objects = [];
    private readonly JsonSerializerOptions _options = ProtocolJson.Options;
    private readonly Dictionary<Type, string> _names = [];
    private readonly List<WireUnion> _unions = [];

    /// <summary>The type of a parameter, a property or a result, given its nullability.</summary>
    public WireType Of(Type type, NullabilityInfo? nullability)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying) return Optional(Of(underlying, null));

        var wire = Required(type, nullability);
        return nullability?.ReadState == NullabilityState.Nullable && !type.IsValueType ? Optional(wire) : wire;
    }

    public NullabilityInfo Nullability(ParameterInfo parameter)
    {
        return _nullability.Create(parameter);
    }

    private static WireType Optional(WireType wire)
    {
        return wire.Codec.StartsWith("opt(", StringComparison.Ordinal)
            ? wire
            : new WireType($"{wire.Annotation} | None", $"opt({wire.Codec})");
    }

    private WireType Required(Type type, NullabilityInfo? nullability)
    {
        if (Primitive(type) is { } primitive) return primitive;
        if (type.IsEnum) return new WireType(NameOf(type, () => AddEnum(type)), $"enum_of({_names[type]})");

        var info = _options.GetTypeInfo(type);
        if (WireShape(info) is { } wireType) return Required(wireType, null);

        switch (info.Kind)
        {
            case JsonTypeInfoKind.Enumerable:
            {
                var element = info.ElementType ?? throw Unsupported(type, "no element type");
                var item = Of(element, nullability?.ElementType ?? Argument(nullability, 0));
                return new WireType($"tuple[{item.Annotation}, ...]", $"list_of({item.Codec})");
            }
            case JsonTypeInfoKind.Dictionary:
            {
                var key = Of(info.KeyType ?? throw Unsupported(type, "no key type"), null);
                var value = Of(info.ElementType ?? throw Unsupported(type, "no value type"), Argument(nullability, 1));
                return new WireType($"Mapping[{key.Annotation}, {value.Annotation}]", $"dict_of({key.Codec}, {value.Codec})");
            }
            case JsonTypeInfoKind.Object when info.PolymorphismOptions is { } polymorphism:
            {
                var name = NameOf(type, () => AddUnion(type, polymorphism));
                return new WireType(name, $"{UnionCodecName(name)}");
            }
            case JsonTypeInfoKind.Object:
            {
                var name = NameOf(type, () => AddObject(type, PyNameOf(type)));
                return new WireType(name, $"obj({name})");
            }
            default:
                throw Unsupported(type, $"kind {info.Kind}");
        }
    }

    /// <summary>The wire type of a Domain collection written through a <c>WireConverter&lt;TModel, TWire&gt;</c>.</summary>
    private Type? WireShape(JsonTypeInfo info)
    {
        var converter = info.Converter.GetType();
        if (!converter.IsGenericType || converter.GetGenericTypeDefinition().Name != "WireConverter`2") return null;

        var wire = converter.GetGenericArguments()[1];
        // The private wire records (HistoryFoldersWire…) take the model's name in Python.
        if (_options.GetTypeInfo(wire).Kind == JsonTypeInfoKind.Object) _names.TryAdd(wire, PyNameOf(info.Type));
        return wire;
    }

    private static NullabilityInfo? Argument(NullabilityInfo? nullability, int index)
    {
        return nullability is { GenericTypeArguments.Length: > 0 } info && index < info.GenericTypeArguments.Length
            ? info.GenericTypeArguments[index]
            : null;
    }

    private static WireType? Primitive(Type type)
    {
        return type switch
        {
            _ when type == typeof(string) || type == typeof(Guid) => new WireType("str", "STR"),
            _ when type == typeof(bool) => new WireType("bool", "BOOL"),
            _ when type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
                   || type == typeof(uint) || type == typeof(ulong) => new WireType("int", "INT"),
            _ when type == typeof(double) || type == typeof(float) || type == typeof(decimal) => new WireType("float", "FLOAT"),
            _ when type == typeof(DateTimeOffset) || type == typeof(DateTime) => new WireType("datetime", "DATETIME"),
            _ when type == typeof(TimeSpan) => new WireType("timedelta", "TIMESPAN"),
            _ => null
        };
    }

    /// <summary>The type's Python name; the first time, the type is added (marked first: a type may refer to itself).</summary>
    private string NameOf(Type type, Action add)
    {
        _names.TryAdd(type, PyNameOf(type));
        if (_added.Add(type)) add();
        return _names[type];
    }

    private static string PyNameOf(Type type)
    {
        // A case of a closed hierarchy (SwitchPlan.Run) is SwitchPlanRun.
        return type.IsNested && type.DeclaringType is { } outer && type.IsSubclassOf(outer)
            ? outer.Name + type.Name
            : type.Name;
    }

    private void AddEnum(Type type)
    {
        var flags = type.IsDefined(typeof(FlagsAttribute), false);
        var members = Enum.GetNames(type)
            .Select(name => (Naming.UpperSnake(name), JsonNamingPolicy.CamelCase.ConvertName(name),
                Convert.ToInt64(Enum.Parse(type, name), System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();
        _enums.Add(new WireEnum(_names[type], flags, members));
    }

    private void AddObject(Type type, string pyName)
    {
        var info = _options.GetTypeInfo(type);
        var fields = new List<WireField>();
        foreach (var property in info.Properties)
        {
            // IgnoreReadOnlyProperties: a computed property (no setter) is never written; the client computes it itself.
            if (property.Get is null || property.Set is null) continue;

            var member = property.AttributeProvider as MemberInfo
                         ?? throw Unsupported(type, $"property {property.Name} without a member");
            var nullability = member switch
            {
                PropertyInfo p => _nullability.Create(p),
                FieldInfo f => _nullability.Create(f),
                _ => null
            };
            var wire = Of(property.PropertyType, nullability);
            fields.Add(new WireField(Naming.Snake(member.Name), property.Name, wire,
                wire.Codec.StartsWith("opt(", StringComparison.Ordinal)));
        }

        var name = _names.TryGetValue(type, out var known) ? known : pyName;
        _objects.Add(new WireObject(name, type, fields, null));
    }

    private void AddUnion(Type type, JsonPolymorphismOptions polymorphism)
    {
        if (polymorphism.TypeDiscriminatorPropertyName != DomainPolymorphism.KindProperty)
            throw Unsupported(type, "a discriminator other than kind");

        var cases = new List<(string Kind, string Case)>();
        foreach (var derived in polymorphism.DerivedTypes)
        {
            var caseType = derived.DerivedType;
            var caseName = NameOf(caseType, () => AddObject(caseType, PyNameOf(caseType)));
            cases.Add((derived.TypeDiscriminator?.ToString() ?? throw Unsupported(type, "a case without a kind"), caseName));
        }

        _unions.Add(new WireUnion(_names[type], cases));
    }

    public static string UnionCodecName(string union)
    {
        return Naming.UpperSnake(union) + "_CODEC";
    }

    private static NotSupportedException Unsupported(Type type, string why)
    {
        return new NotSupportedException($"{type.FullName}: {why}");
    }
}
