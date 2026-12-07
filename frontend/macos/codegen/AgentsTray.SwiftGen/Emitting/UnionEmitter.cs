using AgentsTray.SwiftGen.Model;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>
///     Writes a closed hierarchy as an enum with one case per C# case, each carrying its record as a nested struct; on the
///     wire the case's fields and its <c>"kind"</c> in one object.
/// </summary>
public static class UnionEmitter
{
    public static void Write(SwiftWriter writer, UnionDecl decl)
    {
        writer.Block($"public enum {decl.Name}: WireModel", () =>
        {
            foreach (var item in decl.Cases) writer.Line($"case {item.CaseName}({item.Payload.Name})");
            writer.Line();
            writer.Block("private enum KindKey: String, CodingKey",
                () => writer.Line($"case kind = \"{decl.KindProperty}\""));
            writer.Line();
            WriteDecode(writer, decl);
            writer.Line();
            WriteEncode(writer, decl);
        });
        writer.Line();
        writer.Block($"extension {decl.Name}", () =>
        {
            for (var index = 0; index < decl.Cases.Count; index++)
            {
                if (index > 0) writer.Line();
                ModelEmitter.WriteStruct(writer, decl.Cases[index].Payload);
            }
        });
    }

    private static void WriteDecode(SwiftWriter writer, UnionDecl decl)
    {
        writer.Block("public init(from decoder: any Decoder) throws", () =>
        {
            writer.Line("let container = try decoder.container(keyedBy: KindKey.self)");
            writer.Line("let kind = try container.decode(String.self, forKey: .kind)");
            writer.Line("switch kind {");
            foreach (var item in decl.Cases)
                writer.Line($"case \"{item.Kind}\": self = .{item.CaseName}(try {item.Payload.Name}(from: decoder))");
            writer.Line("default:");
            writer.Line("    throw DecodingError.dataCorruptedError(");
            writer.Line($"        forKey: .kind, in: container, debugDescription: \"{decl.Name}: unknown kind \\(kind)\")");
            writer.Line("}");
        });
    }

    private static void WriteEncode(SwiftWriter writer, UnionDecl decl)
    {
        writer.Block("public func encode(to encoder: any Encoder) throws", () =>
        {
            writer.Line("var container = encoder.container(keyedBy: KindKey.self)");
            writer.Line("switch self {");
            foreach (var item in decl.Cases)
            {
                writer.Line($"case .{item.CaseName}(let value):");
                writer.Line($"    try container.encode(\"{item.Kind}\", forKey: .kind)");
                writer.Line("    try value.encode(to: encoder)");
            }

            writer.Line("}");
        });
    }
}
