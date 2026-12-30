using AgentsToolkit.Backend.Ide;

namespace AgentsToolkit.Backend.Tests.Ide;

public sealed class FolderLinksTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("at-links-").FullName;

    public void Dispose()
    {
        Directory.Delete(_root, true);
    }

    [Fact]
    public void A_folder_without_links_or_one_that_does_not_exist_stays_as_given()
    {
        var plain = Directory.CreateDirectory(Path.Combine(_root, "plain", "site")).FullName;
        var missing = Path.Combine(_root, "missing", "site");

        Assert.Equal(FolderLinks.Resolve(_root) + Path.DirectorySeparatorChar + Path.Combine("plain", "site"),
            FolderLinks.Resolve(plain));
        Assert.Equal(missing, FolderLinks.Resolve(missing));
        Assert.Equal("relative", FolderLinks.Resolve("relative"));
    }

    [Fact]
    public void A_link_anywhere_in_the_folder_leads_to_its_target()
    {
        var target = Directory.CreateDirectory(Path.Combine(_root, "private", "var")).FullName;
        Directory.CreateDirectory(Path.Combine(target, "site"));
        var link = Path.Combine(_root, "var");
        if (!TryLink(link, Path.Combine("private", "var"))) return; // Windows without the right to make symbolic links

        Assert.Equal(FolderLinks.Resolve(Path.Combine(target, "site")), FolderLinks.Resolve(Path.Combine(link, "site")));
        Assert.Equal(FolderLinks.Resolve(target), FolderLinks.Resolve(link + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void A_loop_of_links_stays_as_given()
    {
        var a = Path.Combine(_root, "a");
        if (!TryLink(a, Path.Combine(_root, "b")) || !TryLink(Path.Combine(_root, "b"), a)) return;

        Assert.Equal(a, FolderLinks.Resolve(a));
    }

    private static bool TryLink(string path, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(path, target);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
