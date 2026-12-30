using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace AgentsToolkit.Sandbox.Tests;

/// <summary>
///     The emulator takes the solution's infrastructure (Domain, Core's IO, Logging, Platform, Processes) and never the
///     app's knowledge of the agents (Core's Services): it writes the agents' formats the way the agents do, which is what
///     the app's readers are tested against. The one exception is the sandbox's own user-environment file, which the app
///     reads and writes as FileUserEnvironment.
/// </summary>
public class ArchitectureTests
{
    private const string AppServices = "AgentsToolkit.Core.Services.";

    private static readonly string[] Allowed = ["AgentsToolkit.Core.Services.Installations.Freeze.FileUserEnvironment"];

    /// <summary>
    ///     Layers the emulator never takes. The protocol is not one of them: a played server backend speaks it with the
    ///     protocol's own models and JSON (docs/testing/harness/remote.md), never the backend or the C# client.
    /// </summary>
    private static readonly string[] OtherLayers =
        ["AgentsToolkit.UI", "AgentsToolkit.Persistence", "AgentsToolkit.Cli", "AgentsToolkit.App", "AgentsToolkit.Backend", "AgentsToolkit.Client"];

    [Fact]
    public void The_emulator_uses_no_app_service_and_no_other_layer()
    {
        var used = ReferencedTypes();

        Assert.Contains("AgentsToolkit.Core.IO.SharedFile", used);
        Assert.Empty(used.Where(type => type.StartsWith(AppServices, StringComparison.Ordinal)).Except(Allowed));
        Assert.DoesNotContain(used, type => OtherLayers.Any(layer => type.StartsWith(layer + ".", StringComparison.Ordinal)));
    }

    /// <summary>The full names of the types the emulator's assembly refers to in other assemblies.</summary>
    private static IReadOnlyList<string> ReferencedTypes()
    {
        using var stream = File.OpenRead(typeof(Program).Assembly.Location);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        return reader.TypeReferences.Select(handle => FullName(reader, reader.GetTypeReference(handle))).ToList();
    }

    private static string FullName(MetadataReader reader, TypeReference type)
    {
        var name = reader.GetString(type.Name);
        if (type.ResolutionScope.Kind == HandleKind.TypeReference)
            return FullName(reader, reader.GetTypeReference((TypeReferenceHandle)type.ResolutionScope)) + "+" + name;

        var space = reader.GetString(type.Namespace);
        return space.Length > 0 ? $"{space}.{name}" : name;
    }
}
