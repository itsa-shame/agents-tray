using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using AgentsToolkit.WinUI.Common.Shell;

namespace AgentsToolkit.WinUI.Tests;

/// <summary>
///     The client reaches the backend only through the Protocol's API, over the client (docs/native-clients/PLAN.md): no
///     Core service, no database type, no backend type: the backend is another process. Core's platform, paths, logging
///     and instance code (the app's own single instance) stay allowed.
/// </summary>
public class ArchitectureTests
{
    private static readonly string[] Forbidden =
        ["AgentsToolkit.Core.Services.", "AgentsToolkit.Persistence.", "AgentsToolkit.Backend."];

    [Fact]
    public void The_ui_uses_no_core_service_no_database_and_no_backend()
    {
        var used = ReferencedTypes();

        Assert.Contains("AgentsToolkit.Protocol.IBackend", used);
        Assert.Contains("AgentsToolkit.Client.RemoteBackend", used);
        Assert.DoesNotContain(used, type => Forbidden.Any(prefix => type.StartsWith(prefix, StringComparison.Ordinal)));
    }

    /// <summary>The full names of the types the client's assembly refers to in other assemblies.</summary>
    private static IReadOnlyList<string> ReferencedTypes()
    {
        using var stream = File.OpenRead(typeof(TrayController).Assembly.Location);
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
