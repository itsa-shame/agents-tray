using System.Security.Cryptography;

namespace AgentsTray.Sandbox;

/// <summary>
///     Puts an executable in place the way installers do while the old one may be running: on Windows a running file
///     cannot be overwritten but can be renamed, so the old one is moved aside (<c>&lt;name&gt;.old-&lt;ticks&gt;</c>, removed
///     by a later run); elsewhere the new file is written beside it and moved over it, so a running binary keeps its own
///     copy.
/// </summary>
public static class ExecutableFile
{
    private const string OldMark = ".old-";
    private const UnixFileMode Executable = (UnixFileMode)0b111_101_101;

    /// <summary>Copies <paramref name="source" /> to <paramref name="target" />, executable, replacing what is there.</summary>
    public static void Replace(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        RemoveLeftovers(target);
        var staged = $"{target}.{Environment.ProcessId}.new";
        File.Copy(source, staged, true);
        MakeExecutable(staged);
        if (OperatingSystem.IsWindows() && File.Exists(target))
        {
            try
            {
                File.Move(staged, target, true);
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Running: moved aside below.
            }

            File.Move(target, $"{target}{OldMark}{DateTime.UtcNow.Ticks}");
        }

        File.Move(staged, target, true);
    }

    public static void MakeExecutable(string file)
    {
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, Executable);
    }

    /// <summary>Copies of the file a replacement moved aside earlier; those no longer running go.</summary>
    public static void RemoveLeftovers(string target)
    {
        var folder = Path.GetDirectoryName(target);
        if (folder is null || !Directory.Exists(folder)) return;

        foreach (var old in Directory.EnumerateFiles(folder, Path.GetFileName(target) + OldMark + "*"))
            TryDelete(old);
    }

    public static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Still running or locked: a later run removes it.
        }
    }

    public static string Sha256(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public static string Sha512(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA512.HashData(stream));
    }
}
