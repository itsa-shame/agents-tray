using AgentsToolkit.Core.Services.Launch.Helpers;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class HelperCopyTests
{
    private static readonly DateTime BuiltAt = new(2026, 11, 30, 10, 15, 42, DateTimeKind.Utc);

    [Fact]
    public void Copies_a_missing_helper_with_its_bytes_and_time_into_a_new_folder()
    {
        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        var target = dir.Combine("data", "bin", "agents-toolkit-cli");

        var copied = HelperCopy.Refresh(source, target);

        Assert.True(copied);
        Assert.Equal("new build", File.ReadAllText(target));
        Assert.Equal(BuiltAt, File.GetLastWriteTimeUtc(target));
    }

    [Fact]
    public void Leaves_a_current_copy_alone()
    {
        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        var target = dir.Combine("data", "bin", "agents-toolkit-cli");
        HelperCopy.Refresh(source, target);

        Assert.True(HelperCopy.IsCurrent(source, target));
        Assert.False(HelperCopy.Refresh(source, target));
    }

    [Fact]
    public void Replaces_a_copy_of_another_size()
    {
        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        var target = Installed(dir, "an older, longer build", BuiltAt);

        Assert.True(HelperCopy.Refresh(source, target));
        Assert.Equal("new build", File.ReadAllText(target));
    }

    [Fact]
    public void Replaces_a_copy_of_the_same_size_from_another_time()
    {
        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        var target = Installed(dir, "old build", BuiltAt.AddDays(-3));

        Assert.False(HelperCopy.IsCurrent(source, target));
        Assert.True(HelperCopy.Refresh(source, target));
        Assert.Equal("new build", File.ReadAllText(target));
        Assert.Equal(BuiltAt, File.GetLastWriteTimeUtc(target));
    }

    [Fact]
    public void Leaves_no_temporary_file_behind()
    {
        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        var target = Installed(dir, "old", BuiltAt.AddDays(-1));

        HelperCopy.Refresh(source, target);

        Assert.Equal([target], Directory.GetFiles(Path.GetDirectoryName(target)!));
    }

    [Fact]
    public void Keeps_the_old_file_open_for_a_process_that_still_runs_it()
    {
        if (OperatingSystem
            .IsWindows()) return; // Windows cannot rename over an open file; the copy is used on macOS only.

        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        var target = Installed(dir, "old build", BuiltAt.AddDays(-1));
        using var running =
            new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        HelperCopy.Refresh(source, target);

        using var reader = new StreamReader(running);
        Assert.Equal("old build", reader.ReadToEnd());
        Assert.Equal("new build", File.ReadAllText(target));
    }

    [Fact]
    public void Makes_the_copy_executable_for_everyone_and_writable_for_its_owner()
    {
        if (OperatingSystem.IsWindows()) return;

        using var dir = new TempDir();
        var source = Bundled(dir, "new build");
        File.SetUnixFileMode(source, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var target = dir.Combine("data", "bin", "agents-toolkit-cli");

        HelperCopy.Refresh(source, target);

        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead |
            UnixFileMode.GroupExecute |
            UnixFileMode.OtherRead | UnixFileMode.OtherExecute,
            File.GetUnixFileMode(target));
    }

    [Fact]
    public void A_missing_bundled_helper_is_an_error_and_keeps_the_installed_one()
    {
        using var dir = new TempDir();
        var target = Installed(dir, "old build", BuiltAt);

        Assert.Throws<FileNotFoundException>(() => HelperCopy.Refresh(dir.Combine("app", "missing"), target));
        Assert.Equal("old build", File.ReadAllText(target));
    }

    private static string Bundled(TempDir dir, string content)
    {
        var path = dir.Write(Path.Combine("app", "Contents", "Helpers", "agents-toolkit-cli"), content);
        File.SetLastWriteTimeUtc(path, BuiltAt);
        return path;
    }

    private static string Installed(TempDir dir, string content, DateTime writtenAt)
    {
        var path = dir.Write(Path.Combine("data", "bin", "agents-toolkit-cli"), content);
        File.SetLastWriteTimeUtc(path, writtenAt);
        return path;
    }
}