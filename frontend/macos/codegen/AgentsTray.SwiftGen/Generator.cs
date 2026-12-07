using AgentsTray.SwiftGen.Emitting;
using AgentsTray.SwiftGen.Model;
using AgentsTray.SwiftGen.Walking;

namespace AgentsTray.SwiftGen;

/// <summary>
///     The generated files, by their path from the repository's root: the protocol (constants, API, a file of models per
///     Domain area, the registry of every model), the texts (from the MAUI client's resources, English and Russian) and
///     the marks (the robot, the agents').
/// </summary>
public static class Generator
{
    /// <summary>Where the protocol goes.</summary>
    public const string ProtocolFolder = "frontend/macos/Sources/AgentsTrayProtocol/Generated";

    /// <summary>Where the texts and the marks go.</summary>
    public const string PresentationFolder = "frontend/macos/Sources/AgentsTrayPresentation/Generated";

    /// <summary>The texts' source: the resources every client words its texts from.</summary>
    public const string ResourcesFolder = "frontend/maui/src/AgentsTray.UI/Resources";

    /// <summary>Every folder the generator owns: a Swift file in one it did not write is left over.</summary>
    public static IReadOnlyList<string> Folders { get; } = [ProtocolFolder, PresentationFolder];

    public static IReadOnlyDictionary<string, string> Files(string repositoryRoot)
    {
        var model = ApiWalker.Walk();
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [$"{ProtocolFolder}/BackendProtocol.swift"] = ApiEmitter.Constants(model),
            [$"{ProtocolFolder}/BackendAPI.swift"] = ApiEmitter.Api(model),
            [$"{ProtocolFolder}/WireTypes.swift"] = Registry(model.Declarations),
            [$"{PresentationFolder}/Texts.swift"] = TextsEmitter.Write(
                Resources.Read(Path.Combine(repositoryRoot, ResourcesFolder, "Strings.resx")),
                Resources.Read(Path.Combine(repositoryRoot, ResourcesFolder, "Strings.ru.resx"))),
            [$"{PresentationFolder}/Marks.swift"] = MarksEmitter.Write(),
            [$"{PresentationFolder}/LaunchData.swift"] = LaunchDataEmitter.Write()
        };
        foreach (var group in model.Declarations.GroupBy(decl => decl.Group))
            files[$"{ProtocolFolder}/Models/{group.Key}.swift"] = Models(group.ToList());
        return files;
    }

    private static string Models(IReadOnlyList<SwiftDecl> declarations)
    {
        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line().Line("import Foundation");
        foreach (var decl in declarations)
        {
            writer.Line();
            ModelEmitter.Write(writer, decl);
        }

        return writer.ToString();
    }

    private static string Registry(IReadOnlyList<SwiftDecl> declarations)
    {
        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line();
        writer.Line("/// Every model the protocol carries, by its Swift name (the fixture tests decode by it).");
        writer.Block("public enum WireTypes", () =>
        {
            writer.Line("public static let all: [String: any WireModel.Type] = [");
            foreach (var decl in declarations) writer.Line($"    \"{decl.Name}\": {decl.Name}.self,");
            writer.Line("]");
        });
        return writer.ToString();
    }
}
