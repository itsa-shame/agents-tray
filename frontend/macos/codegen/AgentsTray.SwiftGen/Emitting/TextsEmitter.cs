using System.Text;
using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>
///     Writes <c>Texts</c>: a property per text of the resources (camelCase of its name), read from the language's table,
///     English where the other language lacks one; the language is the app's setting, not the system's. Formats and
///     plurals are hand-written beside it (<c>Texts+Formats.swift</c>).
/// </summary>
public static class TextsEmitter
{
    private static readonly HashSet<string> Taken = ["language", "text", "for", "english", "russian", "table"];

    public static string Write(IReadOnlyList<(string Name, string Value)> english,
        IReadOnlyList<(string Name, string Value)> russian)
    {
        var missing = russian.Select(text => text.Name).Except(english.Select(text => text.Name)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Russian texts without an English one: {string.Join(", ", missing)}");

        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line();
        writer.Line("import AgentsTrayProtocol");
        writer.Line();
        writer.Line($"/// Every text the app shows, from {Generator.ResourcesFolder}/Strings*.resx: English, and Russian where");
        writer.Line("/// the app's language setting asks for it.");
        writer.Block("public struct Texts: Sendable", () =>
        {
            writer.Line("public static let english = Texts(language: .en, table: englishTexts)");
            writer.Line("public static let russian = Texts(language: .ru, table: russianTexts)");
            writer.Line();
            writer.Line("public let language: Language");
            writer.Line("private let table: [String: String]");
            writer.Line();
            writer.Block("private init(language: Language, table: [String: String])", () =>
            {
                writer.Line("self.language = language");
                writer.Line("self.table = table");
            });
            writer.Line();
            writer.Block("public static func `for`(_ language: Language) -> Texts", () =>
                writer.Line("language == .ru ? russian : english"));
            writer.Line();
            writer.Line("/// A text by its resource name; the English one where this language has none.");
            writer.Block("public func text(_ name: String) -> String", () =>
                writer.Line("table[name] ?? englishTexts[name] ?? name"));
            foreach (var (name, _) in english)
            {
                var property = SwiftNames.Camel(name);
                if (Taken.Contains(property)) throw new InvalidOperationException($"the text {name} clashes with Texts.");
                writer.Line();
                writer.Line($"public var {SwiftNames.Member(property)}: String {{ text(\"{name}\") }}");
            }
        });
        WriteTable(writer, "englishTexts", english);
        WriteTable(writer, "russianTexts", russian);
        return writer.ToString();
    }

    private static void WriteTable(SwiftWriter writer, string name, IReadOnlyList<(string Name, string Value)> texts)
    {
        writer.Line();
        writer.Line($"private let {name}: [String: String] = [");
        foreach (var (key, value) in texts) writer.Line($"    \"{key}\": \"{Escape(value)}\",");
        writer.Line("]");
    }

    private static string Escape(string text)
    {
        var escaped = new StringBuilder(text.Length);
        foreach (var character in text.Replace("\r\n", "\n", StringComparison.Ordinal))
            escaped.Append(character switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                '\t' => "\\t",
                '\r' => "\\r",
                _ => character.ToString()
            });
        return escaped.ToString();
    }
}
