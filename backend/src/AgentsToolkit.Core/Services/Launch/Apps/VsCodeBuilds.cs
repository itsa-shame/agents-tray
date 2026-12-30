using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>The VS Code builds the tray's extension runs in, and where each is installed on this machine.</summary>
public static partial class VsCodeBuilds
{
    public static readonly IReadOnlyList<VsCodeBuild> All =
    [
        new(LaunchAppIds.VsCode, "Visual Studio Code", "Microsoft VS Code", "Code.exe", "Visual Studio Code.app", "code",
            Path.Combine(".vscode", "extensions")),
        new(LaunchAppIds.VsCodeInsiders, "Visual Studio Code - Insiders", "Microsoft VS Code Insiders",
            "Code - Insiders.exe", "Visual Studio Code - Insiders.app", "code-insiders",
            Path.Combine(".vscode-insiders", "extensions")),
        new(LaunchAppIds.VsCodium, "VSCodium", "VSCodium", "VSCodium.exe", "VSCodium.app", "codium",
            Path.Combine(".vscode-oss", "extensions")),
        new(LaunchAppIds.Cursor, "Cursor", "cursor", "Cursor.exe", "Cursor.app", "cursor",
            Path.Combine(".cursor", "extensions"))
    ];

    /// <summary>The builds installed here, in <see cref="All" />'s order.</summary>
    public static IEnumerable<FoundApp> Find(HostOs os, Machine machine, Func<string, string?> onPath)
    {
        foreach (var build in All)
            if (Locate(os, machine, build, onPath) is { } found)
                yield return found;
    }

    private static FoundApp? Locate(HostOs os, Machine machine, VsCodeBuild build, Func<string, string?> onPath)
    {
        var extensions = Path.Combine(machine.Home, build.ExtensionsFolder);
        switch (os)
        {
            case HostOs.Windows:
            {
                var exe = new[]
                    {
                        Path.Combine(machine.LocalAppData, "Programs", build.WindowsFolder, build.WindowsExe),
                        Path.Combine(machine.ProgramFiles, build.WindowsFolder, build.WindowsExe),
                        onPath(build.Command + ".cmd") is { } script
                            ? Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(script)) ?? "", build.WindowsExe)
                            : ""
                    }
                    .FirstOrDefault(File.Exists);
                if (exe is null) return null;

                var app = WindowsAppFolder(Path.GetDirectoryName(exe)!, build);
                return Found(build, exe, exe, VersionOf(app), extensions, Path.Combine(app, "out", "cli.js"));
            }
            case HostOs.MacOS:
            {
                var bundle = new[]
                    {
                        Path.Combine(machine.SystemRoot, "Applications", build.MacApp),
                        Path.Combine(machine.Home, "Applications", build.MacApp)
                    }
                    .FirstOrDefault(Directory.Exists);
                if (bundle is null) return null;

                var app = Path.Combine(bundle, "Contents", "Resources", "app");
                // app/bin also holds code-tunnel and others: the build's own command installs extensions.
                var command = Path.Combine(app, "bin", build.Command);
                var cli = File.Exists(command) ? command : null;
                return Found(build, bundle, bundle, VersionOf(app), extensions, cli);
            }
            default:
            {
                if (onPath(build.Command) is not { } command) return null;

                var resolved = Resolve(command);
                var home = Path.GetDirectoryName(Path.GetDirectoryName(resolved)) ?? "";
                return Found(build, command, null, VersionOf(Path.Combine(home, "resources", "app")), extensions,
                    command);
            }
        }
    }

    private static FoundApp Found(VsCodeBuild build, string path, string? icon, string? version, string extensions,
        string? cli)
    {
        return new FoundApp(new LaunchApp(build.Id, LaunchAppKind.VsCode, build.Name, path, icon, version),
            extensions, cli);
    }

    /// <summary>
    ///     A Windows install's resources\app: newer builds keep it in a folder named after their commit
    ///     (<c>&lt;install&gt;\b26542a094\resources\app</c>), which bin\&lt;command&gt;.cmd names; older ones beside the
    ///     executable.
    /// </summary>
    public static string WindowsAppFolder(string home, VsCodeBuild build)
    {
        try
        {
            var script = File.ReadAllText(Path.Combine(home, "bin", build.Command + ".cmd"));
            if (CommitFolder().Match(script) is { Success: true } match)
            {
                var named = Path.Combine(home, match.Groups[1].Value, "resources", "app");
                if (Directory.Exists(named)) return named;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // No script: the folders tell.
        }

        var beside = Path.Combine(home, "resources", "app");
        if (Directory.Exists(beside)) return beside;

        try
        {
            return new DirectoryInfo(home).GetDirectories()
                .Select(folder => Path.Combine(folder.FullName, "resources", "app"))
                .Where(Directory.Exists)
                .OrderByDescending(Directory.GetLastWriteTimeUtc)
                .FirstOrDefault() ?? beside;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return beside;
        }
    }

    /// <summary>The version in the build's app/package.json, when it is there.</summary>
    private static string? VersionOf(string appFolder)
    {
        try
        {
            using var document = JsonRead.TryParse(File.ReadAllText(Path.Combine(appFolder, "package.json")));
            return document?.RootElement.Str("version");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The commit folder in code.cmd's <c>"%~dp0..\&lt;folder&gt;\resources\app\out\cli.js"</c>.</summary>
    [GeneratedRegex(@"%~dp0\.\.\\([^\\""]+)\\resources\\app\\out\\cli\.js", RegexOptions.IgnoreCase)]
    private static partial Regex CommitFolder();

    /// <summary>The file a link on PATH points to (/usr/bin/code → /usr/share/code/bin/code).</summary>
    private static string Resolve(string path)
    {
        try
        {
            return new FileInfo(path).ResolveLinkTarget(true)?.FullName ?? path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return path;
        }
    }
}
