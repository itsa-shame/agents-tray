using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Tests.Helpers;

public sealed class ExecutableFileTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-emu-exe-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void Replace_puts_the_new_file_in_place_and_leaves_nothing_staged()
    {
        var source = Path.Combine(_folder.FullName, "new.bin");
        var target = Path.Combine(_folder.FullName, "bin", "agy.exe");
        File.WriteAllText(source, "new");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, "old");

        ExecutableFile.Replace(source, target);

        Assert.Equal("new", File.ReadAllText(target));
        Assert.Equal(["agy.exe"], Directory.GetFiles(Path.GetDirectoryName(target)!).Select(Path.GetFileName));
    }

    [Fact]
    public void A_file_open_for_running_is_moved_aside_on_windows_and_its_leftover_goes_later()
    {
        if (!OperatingSystem.IsWindows()) return;

        var source = Path.Combine(_folder.FullName, "new.bin");
        var target = Path.Combine(_folder.FullName, "claude.exe");
        File.WriteAllText(source, "new");
        File.WriteAllText(target, "old");
        using (new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
        {
            ExecutableFile.Replace(source, target);
        }

        Assert.Equal("new", File.ReadAllText(target));
        Assert.Single(Directory.GetFiles(_folder.FullName, "claude.exe.old-*"));

        ExecutableFile.RemoveLeftovers(target);
        Assert.Empty(Directory.GetFiles(_folder.FullName, "claude.exe.old-*"));
    }

    [Fact]
    public void Hashes_are_lower_case_hex()
    {
        var file = Path.Combine(_folder.FullName, "a.txt");
        File.WriteAllText(file, "abc");

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", ExecutableFile.Sha256(file));
        Assert.Equal(128, ExecutableFile.Sha512(file).Length);
    }
}
