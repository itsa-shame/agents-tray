using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace AgentsTray.Sandbox.Tools.WinGet;

/// <summary>
///     The fields of a merged WinGet manifest an install needs: the package's name and version and its installers
///     (architecture, type, URL, sha256, the command it adds, and for a zip the portable file inside and its alias).
///     Read line by line from the YAML the source serves; anything else in it is skipped.
/// </summary>
public sealed partial record WinGetManifest(string Id, string Version, string Name, IReadOnlyList<WinGetInstaller> Installers)
{
    public static WinGetManifest Parse(string yaml)
    {
        var top = new Dictionary<string, string>(StringComparer.Ordinal);
        var installers = new List<Dictionary<string, List<string>>>();
        Dictionary<string, List<string>>? current = null;
        string? listKey = null;
        foreach (var raw in yaml.ReplaceLineEndings("\n").Split('\n'))
        {
            if (raw.Trim().Length == 0 || raw.TrimStart().StartsWith('#')) continue;

            var indent = raw.Length - raw.TrimStart().Length;
            if (indent == 0 && !raw.StartsWith('-'))
            {
                current = null;
                if (Field().Match(raw) is { Success: true } field) top[field.Groups[1].Value] = Unquote(field.Groups[2].Value);
                continue;
            }

            if (indent == 0)
            {
                current = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                installers.Add(current);
                listKey = null;
            }

            if (current is null) continue;

            var text = raw.TrimStart();
            if (text.StartsWith("- ", StringComparison.Ordinal) && indent > 0 && listKey is not null &&
                Field().Match(text[2..]) is not { Success: true })
            {
                current[listKey].Add(Unquote(text[2..]));
                continue;
            }

            if (Field().Match(text.TrimStart('-', ' ')) is not { Success: true } entry) continue;

            var (key, value) = (entry.Groups[1].Value, Unquote(entry.Groups[2].Value));
            if (value.Length == 0)
            {
                listKey = key;
                current[key] = [];
            }
            else
            {
                current[key] = [value];
            }
        }

        return new WinGetManifest(top.GetValueOrDefault("PackageIdentifier", ""), top.GetValueOrDefault("PackageVersion", ""),
            top.GetValueOrDefault("PackageName", top.GetValueOrDefault("PackageIdentifier", "")),
            installers.Select(Installer).ToList());
    }

    /// <summary>The installer for this machine's architecture (x64 or arm64), else the first x64 one.</summary>
    public WinGetInstaller? ForThisMachine()
    {
        return For(RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64" : "x64");
    }

    public WinGetInstaller? For(string architecture)
    {
        return Installers.FirstOrDefault(installer => installer.Architecture == architecture) ??
               Installers.FirstOrDefault(installer => installer.Architecture == "x64");
    }

    private static WinGetInstaller Installer(Dictionary<string, List<string>> fields)
    {
        string? One(string key) => fields.TryGetValue(key, out var values) && values.Count > 0 ? values[0] : null;
        return new WinGetInstaller(One("Architecture") ?? "", One("InstallerType") ?? "", One("InstallerUrl") ?? "",
            One("InstallerSha256") ?? "", One("NestedInstallerType"), One("RelativeFilePath"),
            One("PortableCommandAlias") ?? (fields.TryGetValue("Commands", out var commands) ? commands.FirstOrDefault() : null));
    }

    private static string Unquote(string value)
    {
        return value.Trim().Trim('"', '\'');
    }

    [GeneratedRegex(@"^([A-Za-z0-9]+):\s*(.*)$")]
    private static partial Regex Field();
}
