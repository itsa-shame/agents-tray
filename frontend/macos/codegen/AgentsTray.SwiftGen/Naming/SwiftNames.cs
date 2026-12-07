using System.Text.Json;

namespace AgentsTray.SwiftGen.Naming;

/// <summary>Swift spellings of C# names: camelCase members, escaped keywords, type names, the file a type goes to.</summary>
public static class SwiftNames
{
    private static readonly HashSet<string> Keywords =
    [
        "associatedtype", "class", "deinit", "enum", "extension", "fileprivate", "func", "import", "init", "inout",
        "internal", "let", "open", "operator", "private", "precedencegroup", "protocol", "public", "rethrows", "static",
        "struct", "subscript", "typealias", "var", "break", "case", "catch", "continue", "default", "defer", "do", "else",
        "fallthrough", "for", "guard", "if", "in", "repeat", "return", "throw", "switch", "where", "while", "Any", "as",
        "await", "false", "is", "nil", "self", "Self", "super", "throws", "true", "try", "some", "any"
    ];

    /// <summary>Names a generated type must not take: they would hide the standard library's or Foundation's.</summary>
    private static readonly HashSet<string> Reserved =
    [
        "Data", "Date", "URL", "Error", "Result", "Process", "Bundle", "Locale", "Set", "Array", "Dictionary", "String",
        "Int", "Double", "Bool", "Optional", "Task", "Duration", "Decoder", "Encoder", "Notification", "Timer",
        "TimeSpan", "RpcVoid"
    ];

    public static string Camel(string name)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(name);
    }

    /// <summary>A member name as Swift writes it: backticks around a keyword.</summary>
    public static string Member(string name)
    {
        return Keywords.Contains(name) ? "`" + name + "`" : name;
    }

    /// <summary>
    ///     A C# type's Swift name: a nested type joined to its outer type's name (<c>Outer.Inner</c> → <c>OuterInner</c>),
    ///     so every generated type is one name at the module's level.
    /// </summary>
    public static string TypeName(Type type)
    {
        var name = type.DeclaringType is { } outer ? TypeName(outer) + type.Name : type.Name;
        if (Reserved.Contains(name))
            throw new InvalidOperationException($"{type.FullName}: {name} would hide a Swift type; rename it in C#.");
        return name;
    }

    /// <summary>
    ///     The file a type is written to: its namespace after <c>AgentsTray.Domain</c> or <c>AgentsTray.Protocol</c>, joined
    ///     (<c>AgentsTray.Domain.Config.Draft</c> → <c>ConfigDraft</c>), <c>Protocol</c> for the protocol's own models.
    /// </summary>
    public static string Group(Type type)
    {
        var space = type.Namespace ?? "";
        foreach (var root in new[] { "AgentsTray.Domain", "AgentsTray.Protocol" })
        {
            if (space == root) return root == "AgentsTray.Domain" ? "Domain" : "Protocol";
            if (space.StartsWith(root + ".", StringComparison.Ordinal))
            {
                var rest = space[(root.Length + 1)..].Split('.');
                return root == "AgentsTray.Protocol" ? "Protocol" : string.Concat(rest);
            }
        }

        throw new InvalidOperationException($"{type.FullName}: the protocol carries a type outside Domain and Protocol.");
    }
}
