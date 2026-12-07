using AgentsTray.SwiftGen.Model;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>
///     Writes the models: a struct per object (explicit Codable: a missing array or dictionary reads as empty, a nil is
///     left out), an enum per enum, an OptionSet per [Flags] enum, an enum with associated values per closed hierarchy, a
///     typealias per Domain collection with a plain wire shape. Every model is a <c>WireModel</c> (Codable, Hashable,
///     Sendable).
/// </summary>
public static class ModelEmitter
{
    public static void Write(SwiftWriter writer, SwiftDecl decl)
    {
        writer.Line("/// " + decl.Source.FullName?.Replace('+', '.'));
        switch (decl)
        {
            case StructDecl structure:
                WriteStruct(writer, structure);
                break;
            case EnumDecl enumeration:
                WriteEnum(writer, enumeration);
                break;
            case FlagsDecl flags:
                WriteFlags(writer, flags);
                break;
            case UnionDecl union:
                UnionEmitter.Write(writer, union);
                break;
            case AliasDecl alias:
                writer.Line($"public typealias {alias.Name} = {alias.Target.Render()}");
                break;
            default:
                throw new InvalidOperationException($"{decl.Name}: no emitter for {decl.GetType().Name}.");
        }
    }

    public static void WriteStruct(SwiftWriter writer, StructDecl decl)
    {
        writer.Block($"public struct {decl.Name}: WireModel", () =>
        {
            foreach (var field in decl.Fields) writer.Line($"public let {field.Name}: {field.Type.Render()}");
            if (decl.Fields.Count > 0) writer.Line();

            WriteInit(writer, decl);
            writer.Line();
            if (decl.Fields.Count == 0)
            {
                writer.Line("public init(from decoder: any Decoder) throws {}");
                writer.Line();
                writer.Block("public func encode(to encoder: any Encoder) throws",
                    () => writer.Line("_ = encoder.container(keyedBy: AnyCodingKey.self)"));
                return;
            }

            writer.Block("private enum CodingKeys: String, CodingKey", () =>
            {
                foreach (var field in decl.Fields)
                    writer.Line(field.Name.Trim('`') == field.WireName
                        ? $"case {field.Name}"
                        : $"case {field.Name} = \"{field.WireName}\"");
            });
            writer.Line();
            writer.Block("public init(from decoder: any Decoder) throws", () =>
            {
                writer.Line("let container = try decoder.container(keyedBy: CodingKeys.self)");
                foreach (var field in decl.Fields) writer.Line(Decode(field));
            });
            writer.Line();
            writer.Block("public func encode(to encoder: any Encoder) throws", () =>
            {
                writer.Line("var container = encoder.container(keyedBy: CodingKeys.self)");
                foreach (var field in decl.Fields)
                {
                    var method = field.Type is SwiftType.Optional ? "encodeIfPresent" : "encode";
                    writer.Line($"try container.{method}({field.Name}, forKey: .{field.Name})");
                }
            });
        });
    }

    private static void WriteInit(SwiftWriter writer, StructDecl decl)
    {
        var parameters = decl.Fields.Select(field =>
        {
            var fallback = field.Default is "nil" && field.Type is not SwiftType.Optional
                ? field.Type.EmptyValue
                : field.Default ?? (field.Type is SwiftType.Optional ? "nil" : field.Type.EmptyValue);
            var label = field.Name;
            return fallback is null ? $"{label}: {field.Type.Render()}" : $"{label}: {field.Type.Render()} = {fallback}";
        });
        writer.Block($"public init({string.Join(", ", parameters)})", () =>
        {
            foreach (var field in decl.Fields) writer.Line($"self.{field.Name} = {field.Name}");
        });
    }

    private static string Decode(SwiftField field)
    {
        var key = "forKey: ." + field.Name;
        return field.Type switch
        {
            SwiftType.Optional optional =>
                $"{field.Name} = try container.decodeIfPresent({optional.Wrapped.Render()}.self, {key})",
            { EmptyValue: { } empty } =>
                $"{field.Name} = try container.decodeIfPresent({field.Type.Render()}.self, {key}) ?? {empty}",
            _ => $"{field.Name} = try container.decode({field.Type.Render()}.self, {key})"
        };
    }

    private static void WriteEnum(SwiftWriter writer, EnumDecl decl)
    {
        writer.Block($"public enum {decl.Name}: String, WireEnum", () =>
        {
            foreach (var item in decl.Cases)
                writer.Line(item.Name.Trim('`') == item.Wire ? $"case {item.Name}" : $"case {item.Name} = \"{item.Wire}\"");
        });
    }

    private static void WriteFlags(SwiftWriter writer, FlagsDecl decl)
    {
        writer.Block($"public struct {decl.Name}: WireFlags", () =>
        {
            writer.Line("public let rawValue: Int");
            writer.Line();
            writer.Block("public init(rawValue: Int)", () => writer.Line("self.rawValue = rawValue"));
            writer.Line();
            foreach (var flag in decl.Cases.Where(flag => flag.Value != 0))
                writer.Line($"public static let {flag.Name} = {decl.Name}(rawValue: {flag.Value})");
            writer.Line();
            writer.Line("/// The names System.Text.Json writes, each with its value (0: the empty set's name).");
            writer.Line("public static let wireNames: [(name: String, value: Int)] = [");
            foreach (var flag in decl.Cases) writer.Line($"    (\"{flag.Wire}\", {flag.Value}),");
            writer.Line("]");
            writer.Line();
            writer.Block("public init(from decoder: any Decoder) throws", () =>
                writer.Line($"self.init(rawValue: try WireFlagsCoding.decode(decoder, names: Self.wireNames, type: \"{decl.Name}\"))"));
            writer.Line();
            writer.Block("public func encode(to encoder: any Encoder) throws", () =>
                writer.Line("try WireFlagsCoding.encode(rawValue, names: Self.wireNames, to: encoder)"));
        });
    }
}
