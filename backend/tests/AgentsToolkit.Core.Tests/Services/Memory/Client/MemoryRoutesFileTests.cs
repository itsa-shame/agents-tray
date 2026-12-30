using AgentsToolkit.Core.Services.Memory.Client;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Tests.Services.Memory.Client;

/// <summary>The routes of a server's folder copies in the store's home marker.</summary>
public sealed class MemoryRoutesFileTests
{
    private static readonly MemoryRoute Site = new("/home/agents-toolkit/projects/site-0a1b2c3d", "acme-site");
    private static readonly MemoryRoute Notes = new("/home/agents-toolkit/projects/My \"notes\"-11223344", "My \"notes\"");

    [Fact]
    public void Each_copy_is_a_path_route_to_its_project_in_the_default_workspace()
    {
        var text = MemoryRoutesFile.Text([Site, Notes, Site]);

        Assert.Equal(
            MemoryRoutesFile.Header + "\n\n" +
            "[routes.path.\"/home/agents-toolkit/projects/My \\\"notes\\\"-11223344\"]\n" +
            "route_workspace = \"default\"\nroute_project = \"My \\\"notes\\\"\"\n\n" +
            "[routes.path.\"/home/agents-toolkit/projects/site-0a1b2c3d\"]\n" +
            "route_workspace = \"default\"\nroute_project = \"acme-site\"\n",
            text);
        Assert.Equal("", MemoryRoutesFile.Text([]));
    }

    [Fact]
    public void The_marker_is_written_changed_and_removed_with_the_routes()
    {
        using var temp = new TempDir();
        var file = temp.Combine(MemoryRoutesFile.Name);

        Assert.True(MemoryRoutesFile.Apply(temp.Path, []));
        Assert.False(File.Exists(file));

        Assert.True(MemoryRoutesFile.Apply(temp.Path, [Site]));
        Assert.Equal(MemoryRoutesFile.Text([Site]), File.ReadAllText(file));

        Assert.True(MemoryRoutesFile.Apply(temp.Path, [Site, Notes]));
        Assert.Contains("route_project = \"My \\\"notes\\\"\"", File.ReadAllText(file));

        Assert.True(MemoryRoutesFile.Apply(temp.Path, []));
        Assert.False(File.Exists(file));
    }

    [Fact]
    public void A_marker_a_person_made_there_is_left_as_it_is()
    {
        using var temp = new TempDir();
        var file = temp.Write(MemoryRoutesFile.Name, "workspace = \"mine\"\n");

        Assert.False(MemoryRoutesFile.Apply(temp.Path, [Site]));
        Assert.False(MemoryRoutesFile.Apply(temp.Path, []));

        Assert.Equal("workspace = \"mine\"\n", File.ReadAllText(file));
    }
}
