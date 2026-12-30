using System.Diagnostics;

namespace AgentsToolkit.Core.Tests.IO;

/// <summary>
///     A folder reached through a link, as tests make one without elevation: a symbolic link on macOS and Linux, a
///     junction on Windows (<c>mklink /J</c>; a symbolic link there needs a privilege or developer mode).
/// </summary>
public static class FolderLinks
{
    public static void Make(string link, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        var info = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", link, target }) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit(30_000);
        Assert.True(Directory.Exists(link), $"mklink /J {link} {target} made no junction");
    }

    /// <summary>Every link under the folder removed (not what it points to): a recursive delete fails on a junction.</summary>
    public static void RemoveAll(string root)
    {
        if (!Directory.Exists(root)) return;

        var links = Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
            .Where(folder => new DirectoryInfo(folder).LinkTarget is not null).ToList();
        // A symbolic link is unlinked as a file (also one whose target went first); a junction is removed as a folder.
        foreach (var link in links.OrderByDescending(folder => folder.Length))
            if (OperatingSystem.IsWindows()) Directory.Delete(link);
            else File.Delete(link);
    }
}
