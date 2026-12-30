using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Tests.IO;

public sealed class PrivateFileTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void A_write_replaces_the_file_and_a_new_one_is_made_only_once()
    {
        var file = _dir.Combine("ssh", "config");

        PrivateFile.WriteAllText(file, "first");
        PrivateFile.WriteAllText(file, "second");
        var made = PrivateFile.CreateNew(file, "third");

        Assert.False(made);
        Assert.Equal("second", File.ReadAllText(file));
        Assert.True(PrivateFile.CreateNew(_dir.Combine("ssh", "other"), "x"));
        Assert.Equal(2, Directory.GetFiles(_dir.Combine("ssh")).Length); // no temp file left behind
    }

    [Fact]
    public void On_macOS_and_Linux_file_and_folder_are_the_owner_s_alone()
    {
        if (OperatingSystem.IsWindows()) return;

        var folder = _dir.Combine("data");
        Directory.CreateDirectory(folder);
        File.SetUnixFileMode(folder, (UnixFileMode)0b111_101_101);

        PrivateFolder.Ensure(folder);
        PrivateFile.WriteAllText(Path.Combine(folder, "token.key"), "key");

        Assert.Equal(PrivateFolder.OwnerOnly, File.GetUnixFileMode(folder));
        Assert.Equal(PrivateFile.OwnerOnly, File.GetUnixFileMode(Path.Combine(folder, "token.key")));
        Assert.True(PrivateFile.IsOwnerOnly(Path.Combine(folder, "token.key")));
    }
}
