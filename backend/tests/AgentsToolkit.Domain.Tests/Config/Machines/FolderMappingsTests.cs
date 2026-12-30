using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Tests.Config.Machines;

public class FolderMappingsTests
{
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";

    private static readonly FolderMapping Site = new("build-server", "/home/user/Projects/site",
        "/home/agents-toolkit/projects/site-1a2b")
    {
        Ignores = ["bin/", "obj/"],
        LineEndings = LineEndingChoice.Lf,
        ExchangedRefs = new Dictionary<string, string> { ["HEAD"] = Commit, ["refs/heads/main"] = Commit }
    };

    private static readonly FolderMapping Api = new("build-server", "/home/user/Projects/api",
        "/home/agents-toolkit/projects/api-3c4d");

    private static readonly FolderMapping LabSite = Site with { MachineId = "lab" };

    [Fact]
    public void A_mapping_compares_by_value_lists_and_refs_included()
    {
        var copy = Site with
        {
            Ignores = ["bin/", "obj/"],
            ExchangedRefs = new Dictionary<string, string> { ["refs/heads/main"] = Commit, ["HEAD"] = Commit }
        };

        Assert.Equal(Site, copy);
        Assert.Equal(Site.GetHashCode(), copy.GetHashCode());
        Assert.NotEqual(Site, Site with { Ignores = ["bin/"] });
        Assert.NotEqual(Site, Site with { ExchangedRefs = new Dictionary<string, string> { ["HEAD"] = Commit } });
        Assert.NotEqual(Site, Site with { LineEndings = LineEndingChoice.Crlf });
        Assert.Equal(new FolderMappingKey("build-server", "/home/user/Projects/site"), Site.Key);
    }

    [Fact]
    public void Mappings_are_ordered_by_machine_then_folder_and_keep_a_key_once()
    {
        var mappings = new FolderMappings([LabSite, Site, Api, Site with { ServerFolder = "/srv/other" }]);

        Assert.Equal([Api, Site, LabSite], mappings.Items);
        Assert.Equal(new FolderMappings([Api, LabSite, Site]), mappings);
        Assert.Equal([Api, Site], mappings.Of("build-server"));
    }

    [Fact]
    public void This_computer_has_no_mappings()
    {
        Assert.True(new FolderMappings([Site with { MachineId = MachineIds.Local }]).IsEmpty);
    }

    [Fact]
    public void With_replaces_a_mapping_of_the_same_key_and_Without_removes()
    {
        var moved = Site with { ServerFolder = "/home/agents-toolkit/projects/site-9f9f" };
        var mappings = FolderMappings.None.With(Site).With(Api).With(LabSite).With(moved);

        Assert.Equal(moved, mappings.Find(Site.Key));
        Assert.Equal(3, mappings.Items.Count);
        Assert.Null(mappings.Without(Site.Key).Find(Site.Key));
        Assert.Equal([LabSite], mappings.WithoutMachine("build-server").Items);
    }

    [Theory]
    [InlineData("/home/agents-toolkit/projects/site", true)]
    [InlineData("projects/site", false)]
    [InlineData("/", false)]
    [InlineData("/home/a\nb", false)]
    public void A_server_folder_is_a_full_posix_path(string folder, bool valid)
    {
        Assert.Equal(valid, FolderMapping.IsServerFolder(folder));
    }

    [Theory]
    [InlineData("HEAD", true)]
    [InlineData("refs/heads/main", true)]
    [InlineData("refs/tags/v1.0", true)]
    [InlineData("refs/", false)]
    [InlineData("heads/main", false)]
    [InlineData("refs/heads/a..b", false)]
    [InlineData("refs/heads/a b", false)]
    public void A_ref_is_head_or_under_refs(string name, bool valid)
    {
        Assert.Equal(valid, FolderMapping.IsRef(name));
    }

    [Theory]
    [InlineData(Commit, true)]
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", true)]
    [InlineData("0123456789ABCDEF0123456789abcdef01234567", false)]
    [InlineData("0123456", false)]
    public void An_object_id_is_a_full_hash(string id, bool valid)
    {
        Assert.Equal(valid, FolderMapping.IsObjectId(id));
    }

    [Theory]
    [InlineData("bin/", true)]
    [InlineData("*.log", true)]
    [InlineData("  ", false)]
    [InlineData("a\nb", false)]
    public void An_ignore_pattern_is_one_line(string pattern, bool valid)
    {
        Assert.Equal(valid, FolderMapping.IsPattern(pattern));
    }

    [Fact]
    public void Line_endings_have_codes_both_ways()
    {
        foreach (var choice in Enum.GetValues<LineEndingChoice>())
            Assert.Equal(choice, LineEndingChoices.Parse(LineEndingChoices.Code(choice)));

        Assert.Equal(LineEndingChoice.Crlf, LineEndingChoices.Parse(" CRLF "));
        Assert.Null(LineEndingChoices.Parse("auto"));
    }
}
