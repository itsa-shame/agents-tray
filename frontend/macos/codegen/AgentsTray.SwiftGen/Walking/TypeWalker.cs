using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AgentsTray.Protocol.Json;
using AgentsTray.SwiftGen.Model;
using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Walking;

/// <summary>
///     Maps the C# types the protocol carries to Swift, the way System.Text.Json writes them with
///     <see cref="ProtocolJson.Options" />: its metadata gives the wire names, the properties it writes (computed ones
///     are left out), the collections, the closed hierarchies and the converters of Domain's collections. Each named type
///     met becomes one <see cref="SwiftDecl" />.
/// </summary>
public sealed class TypeWalker
{
    private readonly Dictionary<Type, SwiftDecl> _declarations = [];
    private readonly NullabilityInfoContext _nullability = new();
    private readonly JsonSerializerOptions _options = ProtocolJson.Options;
    private readonly HashSet<Type> _walking = [];

    public IReadOnlyList<SwiftDecl> Declarations =>
        _declarations.Values.OrderBy(decl => decl.Group, StringComparer.Ordinal)
            .ThenBy(decl => decl.Name, StringComparer.Ordinal).ToList();

    /// <summary>A property's or a parameter's Swift type, with its nullability read from the C# annotations.</summary>
    public SwiftType Map(Type type, NullabilityInfo? nullability)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying) return new SwiftType.Optional(MapNonNull(underlying, null));

        var mapped = MapNonNull(type, nullability);
        return !type.IsValueType && nullability?.ReadState == NullabilityState.Nullable
            ? new SwiftType.Optional(mapped)
            : mapped;
    }

    public SwiftType MapProperty(PropertyInfo property)
    {
        return Map(property.PropertyType, _nullability.Create(property));
    }

    public SwiftType MapParameter(ParameterInfo parameter)
    {
        return Map(parameter.ParameterType, _nullability.Create(parameter));
    }

    private SwiftType MapNonNull(Type type, NullabilityInfo? nullability)
    {
        if (Primitives.Swift(type) is { } primitive) return new SwiftType.Named(primitive);
        if (type.IsEnum) return Declare(type, () => EnumOf(type));

        var info = _options.GetTypeInfo(type);
        if (WireShape(info) is { } wire) return Declare(type, () => WireDeclaration(type, wire));

        return info.Kind switch
        {
            JsonTypeInfoKind.Enumerable => new SwiftType.Array(Map(info.ElementType!, Argument(nullability, type, 0))),
            JsonTypeInfoKind.Dictionary => new SwiftType.Dictionary(MapKey(info.KeyType!),
                Map(info.ElementType!, Argument(nullability, type, 1))),
            JsonTypeInfoKind.Object when info.PolymorphismOptions is { DerivedTypes.Count: > 0 } =>
                Declare(type, () => UnionOf(type, info)),
            JsonTypeInfoKind.Object => Declare(type, () => StructOf(type, SwiftNames.TypeName(type), info)),
            _ => throw new InvalidOperationException($"{type.FullName}: no Swift shape for JSON kind {info.Kind}.")
        };
    }

    /// <summary>A dictionary's key: a string, or an enum System.Text.Json writes by name.</summary>
    private SwiftType MapKey(Type key)
    {
        if (key == typeof(string)) return new SwiftType.Named("String");
        if (key.IsEnum) return MapNonNull(key, null);
        throw new InvalidOperationException($"{key.FullName}: a dictionary key must be a string or an enum.");
    }

    /// <summary>
    ///     The nullability of a collection's element: the array's element, the generic collection's argument
    ///     (<paramref name="dictionaryIndex" /> for a dictionary's value), unknown for anything else.
    /// </summary>
    private static NullabilityInfo? Argument(NullabilityInfo? nullability, Type type, int dictionaryIndex)
    {
        if (nullability is null) return null;
        if (type.IsArray) return nullability.ElementType;

        var arguments = nullability.GenericTypeArguments;
        if (arguments.Length == 0) return null;
        return arguments.Length > dictionaryIndex ? arguments[dictionaryIndex] : arguments[^1];
    }

    private SwiftType Declare(Type type, Func<SwiftDecl> build)
    {
        var name = SwiftNames.TypeName(type);
        if (_declarations.ContainsKey(type) || !_walking.Add(type)) return new SwiftType.Named(name);

        try
        {
            var decl = build();
            var clash = _declarations.Values.FirstOrDefault(other => other.Name == decl.Name);
            if (clash is not null)
                throw new InvalidOperationException(
                    $"{type.FullName} and {clash.Source.FullName} would both be {decl.Name} in Swift.");
            _declarations[type] = decl;
            return new SwiftType.Named(decl.Name);
        }
        finally
        {
            _walking.Remove(type);
        }
    }

    private static SwiftDecl EnumOf(Type type)
    {
        var name = SwiftNames.TypeName(type);
        var group = SwiftNames.Group(type);
        var names = Enum.GetNames(type);
        if (!type.IsDefined(typeof(FlagsAttribute), false))
            return new EnumDecl(name, group, type,
                names.Select(member => new EnumCase(SwiftNames.Member(SwiftNames.Camel(member)), SwiftNames.Camel(member)))
                    .ToList());

        var cases = names.Select(member => new FlagCase(SwiftNames.Member(SwiftNames.Camel(member)),
                SwiftNames.Camel(member), Convert.ToInt64(Enum.Parse(type, member), null)))
            .ToList();
        return new FlagsDecl(name, group, type, cases);
    }

    /// <summary>The shape a Domain collection takes on the wire, when a <see cref="WireConverter{T,TWire}" /> writes it.</summary>
    private static Type? WireShape(JsonTypeInfo info)
    {
        var converter = info.Converter.GetType();
        return converter.IsGenericType && converter.GetGenericTypeDefinition() == typeof(WireConverter<,>)
            ? converter.GetGenericArguments()[1]
            : null;
    }

    private SwiftDecl WireDeclaration(Type type, Type wire)
    {
        var name = SwiftNames.TypeName(type);
        var info = _options.GetTypeInfo(wire);
        if (info.Kind == JsonTypeInfoKind.Object) return StructOf(wire, name, info) with { Group = SwiftNames.Group(type) };

        return new AliasDecl(name, SwiftNames.Group(type), type, Map(wire, null));
    }

    private UnionDecl UnionOf(Type type, JsonTypeInfo info)
    {
        var polymorphism = info.PolymorphismOptions!;
        var cases = polymorphism.DerivedTypes.Select(derived =>
        {
            var kind = derived.TypeDiscriminator as string
                       ?? throw new InvalidOperationException($"{derived.DerivedType.FullName}: the kind is not a string.");
            var payload = StructOf(derived.DerivedType, derived.DerivedType.Name, _options.GetTypeInfo(derived.DerivedType));
            return new UnionCase(SwiftNames.Member(kind), kind, payload);
        }).ToList();
        return new UnionDecl(SwiftNames.TypeName(type), SwiftNames.Group(type), type,
            polymorphism.TypeDiscriminatorPropertyName, cases);
    }

    /// <summary>An object's fields: the properties System.Text.Json writes (a public setter or init; computed ones skipped).</summary>
    private StructDecl StructOf(Type type, string name, JsonTypeInfo info)
    {
        var defaults = ConstructorDefaults.Of(type);
        var fields = info.Properties
            .Where(property => property.Set is not null && !property.IsExtensionData)
            .Select(property => new SwiftField(SwiftNames.Member(property.Name), property.Name, TypeOf(type, property),
                defaults.GetValueOrDefault(property.Name)))
            .ToList();
        return new StructDecl(name, SwiftNames.Group(type), type, fields);
    }

    private SwiftType TypeOf(Type owner, JsonPropertyInfo property)
    {
        return property.AttributeProvider switch
        {
            PropertyInfo member => MapProperty(member),
            _ => throw new InvalidOperationException($"{owner.FullName}.{property.Name}: only properties are carried.")
        };
    }
}
