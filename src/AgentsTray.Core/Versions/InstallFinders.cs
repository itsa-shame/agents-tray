using AgentsTray.Core.Platform;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Versions;

/// <summary>
///     One scan of one agent: the installs found so far and every path they own (a WinGet link and its package's exe, a
///     Homebrew link and its Caskroom binary), so PATH's matches that belong to one of them are not listed again.
/// </summary>
internal sealed class ScanContext(
    InstallEnvironment env,
    AgentKind agent,
    IVersionProbe probe,
    IUninstallRegistry registry)
{
    private readonly List<AgentInstall> _installs = [];
    private readonly List<string> _owned = [];

    public InstallEnvironment Env { get; } = env;

    public AgentKind Agent { get; } = agent;

    public IVersionProbe Probe { get; } = probe;

    public IUninstallRegistry Registry { get; } = registry;

    public IReadOnlyList<AgentInstall> Installs => _installs;

    public HostOs Os => Env.Os;

    public bool Owns(string path)
    {
        return _owned.Any(owned => AgentInstalls.SamePath(owned, path));
    }

    /// <summary>Adds an install unless its executable is taken; <paramref name="owned" /> are its other paths.</summary>
    public void Add(AgentInstall install, params IEnumerable<string?> owned)
    {
        if (Owns(install.Executable)) return;

        _installs.Add(install);
        _owned.Add(install.Executable);
        _owned.AddRange(owned.OfType<string>());
    }

    /// <summary>The version from files, else asked from the executable.</summary>
    public string? VersionOr(string? fromFiles, string executable)
    {
        return fromFiles ?? Probe.Version(Agent, executable);
    }
}

/// <summary>The searches every agent shares: PATH, npm and bun globals, Homebrew casks, WinGet packages.</summary>
internal static class InstallFinders
{
    private const string WinGetSource = "_Microsoft.Winget.Source_8wekyb3d8bbwe";

    /// <summary>The file names a command can have: on Windows in PATHEXT's usual order (exe before bat before cmd).</summary>
    public static IReadOnlyList<string> CommandFiles(HostOs os, string command)
    {
        return os == HostOs.Windows ? [command + ".exe", command + ".bat", command + ".cmd"] : [command];
    }

    /// <summary>Every match of the command on PATH, in the order a shell tries them.</summary>
    public static IReadOnlyList<string> OnPath(InstallEnvironment env, string command)
    {
        return env.PathEntries
            .Select(AgentInstalls.Normalize)
            .Where(entry => entry.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .SelectMany(entry => CommandFiles(env.Os, command).Select(file => Path.Combine(entry, file)))
            .Where(File.Exists)
            .ToList();
    }

    public static string? FirstExisting(params IEnumerable<string> paths)
    {
        return paths.FirstOrDefault(File.Exists);
    }

    /// <summary>Versions named by the entries (files or folders) of a folder, newest first.</summary>
    public static IReadOnlyList<string> VersionsIn(string? folder)
    {
        if (folder is null || !Directory.Exists(folder)) return [];

        try
        {
            return Directory.EnumerateFileSystemEntries(folder)
                .Select(entry => VersionFiles.FolderVersion(Path.GetFileName(entry)))
                .OfType<SemanticVersion>()
                .Distinct()
                .OrderDescending()
                .Select(version => version.ToString())
                .ToList();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>
    ///     Global npm packages: in each prefix (the usual ones and every PATH entry) the command's shim or link and the
    ///     package's package.json beside it (Windows: <c>&lt;prefix&gt;\node_modules</c>; elsewhere
    ///     <c>&lt;prefix&gt;/lib/node_modules</c>).
    /// </summary>
    public static void Npm(ScanContext scan, string command, string package)
    {
        var windows = scan.Os == HostOs.Windows;
        var binFolders = scan.Env.NpmPrefixes
            .Select(prefix => windows ? prefix : Path.Combine(prefix, "bin"))
            .Concat(scan.Env.PathEntries.Select(AgentInstalls.Normalize))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var bin in binFolders)
        {
            var shim = FirstExisting(windows ? [Path.Combine(bin, command + ".cmd")] : [Path.Combine(bin, command)]);
            if (shim is null || PointsInto(shim, "Caskroom")) continue;

            var modules = windows
                ? Path.Combine(bin, "node_modules")
                : Path.Combine(Path.GetDirectoryName(bin) ?? bin, "lib", "node_modules");
            var manifest = Path.Combine([modules, .. package.Split('/'), "package.json"]);
            if (File.Exists(manifest))
                scan.Add(new AgentInstall(scan.Agent, InstallMethod.Npm, shim,
                    VersionFiles.PackageJsonVersion(manifest)) { PackageId = package });
        }
    }

    /// <summary>A global bun package: <c>~/.bun/bin/&lt;command&gt;</c> over <c>~/.bun/install/global/node_modules</c>.</summary>
    public static void Bun(ScanContext scan, string command, string package)
    {
        var bun = Path.Combine(scan.Env.Home, ".bun");
        var shim = FirstExisting(CommandFiles(scan.Os, command).Select(file => Path.Combine(bun, "bin", file)));
        var manifest = Path.Combine([bun, "install", "global", "node_modules", .. package.Split('/'), "package.json"]);
        if (shim is not null && File.Exists(manifest))
            scan.Add(new AgentInstall(scan.Agent, InstallMethod.Bun, shim, VersionFiles.PackageJsonVersion(manifest))
                { PackageId = package });
    }

    /// <summary>
    ///     Homebrew casks (macOS and Linux): the newest version folder under <c>&lt;prefix&gt;/Caskroom/&lt;cask&gt;</c>, run
    ///     through <c>&lt;prefix&gt;/bin/&lt;command&gt;</c> (or the binary in the version folder when there is no link).
    /// </summary>
    public static void Homebrew(ScanContext scan, string command, string binary, params string[] casks)
    {
        if (scan.Os == HostOs.Windows) return;

        foreach (var prefix in scan.Env.BrewPrefixes)
        foreach (var cask in casks)
        {
            var caskroom = Path.Combine(prefix, "Caskroom", cask);
            var newest = NewestVersionFolder(caskroom);
            if (newest is null) continue;

            var folder = Path.Combine(caskroom, newest.Value.Name);
            var inCask = FirstExisting(Path.Combine(folder, binary), Path.Combine(folder, "bin", binary));
            var executable = FirstExisting(Path.Combine(prefix, "bin", command)) ?? inCask;
            if (executable is not null)
                scan.Add(
                    new AgentInstall(scan.Agent, InstallMethod.Homebrew, executable, newest.Value.Version.ToString())
                        { PackageId = cask }, inCask);
        }
    }

    /// <summary>
    ///     A WinGet portable package (user or machine scope): its exe in <c>WinGet\Packages\&lt;id&gt;_…</c>, run through the
    ///     link in <c>WinGet\Links</c> when there is one. The version comes from WinGet's uninstall entry, the exe's file
    ///     version, or the exe itself; <paramref name="askFirst" /> asks the exe first (an agent that updates itself in
    ///     place).
    /// </summary>
    public static void WinGet(ScanContext scan, string command, string packageId, string exePattern,
        bool askFirst = false)
    {
        if (scan.Os != HostOs.Windows) return;

        var roots = new[]
        {
            scan.Env.LocalAppData is { } local ? Path.Combine(local, "Microsoft", "WinGet") : null,
            scan.Env.ProgramFiles is { } programs ? Path.Combine(programs, "WinGet") : null
        };
        foreach (var root in roots.OfType<string>())
        {
            var key = packageId + WinGetSource;
            var folder = Path.Combine(root, "Packages", key);
            var packaged = FirstExisting(Path.Combine(folder, command + ".exe")) ?? FirstMatch(folder, exePattern);
            if (packaged is null) continue;

            var executable = FirstExisting(Path.Combine(root, "Links", command + ".exe")) ?? packaged;
            var version = askFirst
                ? scan.Probe.Version(scan.Agent, executable) ?? scan.Registry.DisplayVersion(key)
                : scan.VersionOr(scan.Registry.DisplayVersion(key) ?? VersionFiles.ExecutableFileVersion(packaged),
                    executable);
            scan.Add(
                new AgentInstall(scan.Agent, InstallMethod.WinGet, executable,
                    SemanticVersion.Find(version)?.ToString()) { PackageId = packageId },
                packaged);
        }
    }

    /// <summary>Whatever else PATH runs for the command: listed as <see cref="InstallMethod.Other" />, its version asked.</summary>
    public static void OthersOnPath(ScanContext scan, IReadOnlyList<string> onPath)
    {
        foreach (var executable in onPath.Where(path => !scan.Owns(path)))
            scan.Add(new AgentInstall(scan.Agent, InstallMethod.Other, executable,
                scan.Probe.Version(scan.Agent, executable)));
    }

    /// <summary>A symlink whose target path contains <paramref name="part" /> (a Homebrew link into its Caskroom).</summary>
    public static bool PointsInto(string path, string part)
    {
        try
        {
            return new FileInfo(path).LinkTarget is { } target && target.Contains(part, StringComparison.Ordinal);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static (string Name, SemanticVersion Version)? NewestVersionFolder(string folder)
    {
        if (!Directory.Exists(folder)) return null;

        try
        {
            return Directory.EnumerateDirectories(folder)
                .Select(path => Path.GetFileName(path))
                .Select(name => (Name: name, Version: VersionFiles.FolderVersion(name)))
                .Where(entry => entry.Version is not null)
                .Select(entry => (entry.Name, Version: entry.Version!))
                .OrderByDescending(entry => entry.Version)
                .Cast<(string, SemanticVersion)?>()
                .FirstOrDefault();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? FirstMatch(string folder, string pattern)
    {
        try
        {
            return Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, pattern).Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault()
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}