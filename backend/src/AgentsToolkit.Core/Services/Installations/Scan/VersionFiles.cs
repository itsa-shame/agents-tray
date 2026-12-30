using System.Diagnostics;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.Installations.Scan;

/// <summary>
///     Reads an install's version from the files its installer leaves, without running the agent: an npm package's
///     package.json, Codex's codex-package.json, a Homebrew Caskroom or release folder's name, the dpkg / apk databases,
///     a Windows executable's file version.
/// </summary>
public static partial class VersionFiles
{
    /// <summary>
    ///     The <c>version</c> of a package.json (npm) or codex-package.json (Codex standalone); null when missing or not
    ///     a version.
    /// </summary>
    public static string? PackageJsonVersion(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;

            using var document = JsonRead.TryParse(SharedFile.ReadAllText(path));
            return document is not null && document.RootElement.IsObject()
                ? SemanticVersion.Parse(document.RootElement.Str("version"))?.ToString()
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    ///     The version a folder is named after: a Caskroom version (<c>1.5.18,6386224290725888</c>: the build after the
    ///     comma),
    ///     a Codex release (<c>0.172.0-x86_64-pc-windows-msvc</c>: the target after the version) or a plain one.
    /// </summary>
    public static SemanticVersion? FolderVersion(string name)
    {
        var head = name.Split(',')[0];
        return SemanticVersion.Parse(head) ?? (ReleaseFolder().Match(head) is { Success: true } match
            ? SemanticVersion.Parse(match.Groups[1].Value)
            : null);
    }

    /// <summary>The upstream version of an installed package in dpkg's status file (<c>2.1.330-1</c> gives 2.1.330).</summary>
    public static string? DpkgVersion(string status, string package)
    {
        foreach (var block in status.ReplaceLineEndings("\n").Split("\n\n"))
        {
            var fields = Fields(block, ':');
            if (fields.GetValueOrDefault("Package") == package
                && fields.GetValueOrDefault("Status") is { } state &&
                state.EndsWith(" installed", StringComparison.Ordinal))
                return Upstream(fields.GetValueOrDefault("Version"));
        }

        return null;
    }

    /// <summary>The upstream version of a package in apk's installed database (<c>P:</c> name, <c>V:</c> version).</summary>
    public static string? ApkVersion(string installed, string package)
    {
        foreach (var block in installed.ReplaceLineEndings("\n").Split("\n\n"))
        {
            var lines = block.Split('\n');
            if (lines.Any(line => line == "P:" + package))
            {
                var version = lines.FirstOrDefault(line => line.StartsWith("V:", StringComparison.Ordinal));
                return Upstream(version?[2..]);
            }
        }

        return null;
    }

    /// <summary>A Windows executable's file version (<c>2.1.332.0</c> gives 2.1.332); null elsewhere or without one.</summary>
    public static string? ExecutableFileVersion(string path)
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(path)) return null;

        try
        {
            var info = FileVersionInfo.GetVersionInfo(path);
            return SemanticVersion.Find(info.ProductVersion)?.ToString() ??
                   SemanticVersion.Find(info.FileVersion)?.ToString();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FileNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The text file at <paramref name="path" />, or null when it cannot be read.</summary>
    public static string? TryRead(string path)
    {
        try
        {
            return File.Exists(path) ? SharedFile.ReadAllText(path) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>A distribution package's version without its epoch (<c>1:</c>) and packaging revision (<c>-1</c>, <c>-r0</c>).</summary>
    private static string? Upstream(string? packageVersion)
    {
        if (packageVersion is null) return null;

        var text = packageVersion.Trim();
        var epoch = text.IndexOf(':');
        text = epoch >= 0 ? text[(epoch + 1)..] : text;
        var revision = text.LastIndexOf('-');
        text = revision > 0 ? text[..revision] : text;
        return SemanticVersion.Parse(text)?.ToString();
    }

    private static Dictionary<string, string> Fields(string block, char separator)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in block.Split('\n'))
        {
            var at = line.IndexOf(separator);
            if (at > 0 && !char.IsWhiteSpace(line[0])) fields[line[..at]] = line[(at + 1)..].Trim();
        }

        return fields;
    }

    [GeneratedRegex(@"^(\d+\.\d+\.\d+(?:-(?:alpha|beta|rc)\.\d+)?)-[A-Za-z0-9_]+(?:-[A-Za-z0-9_]+)+$")]
    private static partial Regex ReleaseFolder();
}