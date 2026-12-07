namespace AgentsTray.SwiftGen.Model;

/// <summary>
///     A Swift declaration the generator writes: one per C# type the protocol carries. <see cref="Group" /> is the file it
///     goes into (the C# namespace's area); <see cref="Source" /> the C# type, for the comment above it.
/// </summary>
public abstract record SwiftDecl(string Name, string Group, Type Source);

/// <summary>
///     A property: its Swift name, its name on the wire, its type, and the Swift literal of the C# constructor's default
///     for it (null: none, or one Swift cannot spell).
/// </summary>
public sealed record SwiftField(string Name, string WireName, SwiftType Type, string? Default = null);

/// <summary>A record or class written as a JSON object.</summary>
public sealed record StructDecl(string Name, string Group, Type Source, IReadOnlyList<SwiftField> Fields)
    : SwiftDecl(Name, Group, Source);

/// <summary>An enum written as its camelCase name.</summary>
public sealed record EnumDecl(string Name, string Group, Type Source, IReadOnlyList<EnumCase> Cases)
    : SwiftDecl(Name, Group, Source);

/// <summary>A [Flags] enum, written as its set names joined by ", " (System.Text.Json's string enum converter).</summary>
public sealed record FlagsDecl(string Name, string Group, Type Source, IReadOnlyList<FlagCase> Cases)
    : SwiftDecl(Name, Group, Source);

/// <summary>A closed hierarchy: an abstract record whose cases carry <c>"kind"</c>.</summary>
public sealed record UnionDecl(
    string Name,
    string Group,
    Type Source,
    string KindProperty,
    IReadOnlyList<UnionCase> Cases) : SwiftDecl(Name, Group, Source);

/// <summary>A Domain collection written in a plain wire shape (an array or a dictionary).</summary>
public sealed record AliasDecl(string Name, string Group, Type Source, SwiftType Target) : SwiftDecl(Name, Group, Source);

public sealed record EnumCase(string Name, string Wire);

public sealed record FlagCase(string Name, string Wire, long Value);

/// <summary>A case of a closed hierarchy: its Swift case name, its <c>"kind"</c> and its fields.</summary>
public sealed record UnionCase(string CaseName, string Kind, StructDecl Payload);
