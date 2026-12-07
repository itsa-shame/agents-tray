using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Tests;

public class GeneratedSwiftTests
{
    private static readonly IReadOnlyDictionary<string, string> Files = Generator.Files(RepositoryFolder.Root);

    [Fact]
    public void The_committed_Swift_is_what_the_generator_writes()
    {
        var stale = OutputFolder.Differing(RepositoryFolder.Root, Files);

        Assert.True(stale.Count == 0,
            $"Generated Swift is stale ({string.Join(", ", stale)}): run frontend/macos/scripts/generate-protocol.sh");
    }

    [Fact]
    public void No_generated_file_is_left_over()
    {
        Assert.Empty(OutputFolder.Stale(RepositoryFolder.Root, Files));
    }

    [Fact]
    public void Every_method_of_the_api_has_a_swift_call()
    {
        var api = Files[$"{Generator.ProtocolFolder}/BackendAPI.swift"];
        var methods = typeof(Protocol.IBackend).GetProperties()
            .Where(property => property.PropertyType.IsInterface && property.PropertyType.Name != "IBackendState")
            .SelectMany(property => property.PropertyType.GetMethods().Where(method => !method.IsSpecialName))
            .ToList();

        Assert.NotEmpty(methods);
        Assert.All(methods, method =>
        {
            var name = SwiftNames.Camel(method.Name[..^"Async".Length]);
            Assert.Contains($" {SwiftNames.Member(name)}(", api, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Every_text_has_a_property()
    {
        var texts = Files[$"{Generator.PresentationFolder}/Texts.swift"];
        var english = Emitting.Resources.Read(
            Path.Combine(RepositoryFolder.Root, Generator.ResourcesFolder, "Strings.resx"));

        Assert.True(english.Count > 100);
        Assert.All(english, text => Assert.Contains($"{{ text(\"{text.Name}\") }}", texts, StringComparison.Ordinal));
    }
}
