using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using AgentsTray.UI.Common.Hosting;

namespace AgentsTray.UI.Tests;

/// <summary>
///     The UI reaches the backend only through the Protocol's API (docs/native-clients/PLAN.md): no Core service and no
///     database type, and of the backend only what the hosting needs to open it in this process. Core's platform, paths,
///     logging and instance code stay allowed until the instance channel moves into the backend.
/// </summary>
public class ArchitectureTests
{
    private static readonly string[] Forbidden = ["AgentsTray.Core.Services.", "AgentsTray.Persistence."];

    private static readonly string[] BackendHosting =
        ["AgentsTray.Backend.BackendFactory", "AgentsTray.Backend.BackendOptions", "AgentsTray.Backend.LocalBackend"];

    [Fact]
    public void The_ui_uses_no_core_service_and_no_database()
    {
        var used = ReferencedTypes();

        Assert.Contains("AgentsTray.Protocol.IBackend", used);
        Assert.DoesNotContain(used, type => Forbidden.Any(prefix => type.StartsWith(prefix, StringComparison.Ordinal)));
    }

    [Fact]
    public void Of_the_backend_the_ui_only_opens_it()
    {
        var backend = ReferencedTypes()
            .Where(type => type.StartsWith("AgentsTray.Backend.", StringComparison.Ordinal))
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(BackendHosting, backend);
    }

    /// <summary>The full names of the types the UI's assembly refers to in other assemblies.</summary>
    private static IReadOnlyList<string> ReferencedTypes()
    {
        using var stream = File.OpenRead(typeof(AppServices).Assembly.Location);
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
